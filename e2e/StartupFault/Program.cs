// ═══════════════════════════════════════════════════════════════════════
//  StartupFault — regression test for issue #150.
//
//  Crash report: a second instance started while another one already held
//  the port died with an AggregateException → Win32Exception (5) "Access is
//  denied" thrown by Microsoft.Extensions.Logging, instead of the readable
//  "address already in use" message.
//
//  Why: on Windows WebApplication.CreateBuilder registers the EventLog
//  logger by default, writing to the ".NET Runtime" source. A standard user
//  may not have write access to it, and Microsoft.Extensions.Logging
//  rethrows a provider failure — so the log of the hosted-service startup
//  fault (Kestrel failing to bind) replaced the real AddressInUseException.
//  Program.cs now disables that provider; the headless path recognises the
//  bind conflict and exits 1 with a readable message.
//
//  The harness starts one headless instance on a fixed port, waits for
//  /health, then starts a second one on the same port and asserts that it
//  exits with code 1, prints "already in use", and never surfaces a
//  Win32Exception / unhandled-exception report.
//
//  Usage: dotnet run --project e2e\StartupFault [path-to-agent]
//         (default: bin\Debug\net10.0\agent[.exe] — a DEBUG build, like
//          CliFlags, so the autostart registration is skipped. On
//          Linux/macOS set DOTNET_ROOT if the apphost cannot find the runtime.)
//  Exit code 0 = all checks passed. Requires port 5399 to be free.
// ═══════════════════════════════════════════════════════════════════════
using System.Diagnostics;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Text;

internal static class Program
{
    private const int Port = 5399;

    private static int _pass, _fail;

    private static void Check(string name, bool ok, string? detail = null)
    {
        if (ok) { _pass++; Console.WriteLine($"  OK   {name}"); }
        else { _fail++; Console.WriteLine($"  FAIL {name}{(detail == null ? "" : "  — " + detail)}"); }
    }

    private static bool PortBusy(int port) =>
        IPGlobalProperties.GetIPGlobalProperties()
            .GetActiveTcpListeners().Any(e => e.Port == port);

    /// <summary>Starts the agent with both console streams drained into <paramref name="output"/>.</summary>
    private static Process Start(string exe, string workingDirectory, string arguments, out StringBuilder output)
    {
        var captured = new StringBuilder();
        var startInfo = new ProcessStartInfo(exe)
        {
            WorkingDirectory = workingDirectory,
            Arguments = arguments,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        var process = new Process { StartInfo = startInfo };
        process.OutputDataReceived += (_, e) => { if (e.Data != null) lock (captured) captured.AppendLine(e.Data); };
        process.ErrorDataReceived += (_, e) => { if (e.Data != null) lock (captured) captured.AppendLine(e.Data); };
        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        output = captured;
        return process;
    }

    private static async Task<bool> WaitForHealthAsync(string url, TimeSpan timeout)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        var watch = Stopwatch.StartNew();
        while (watch.Elapsed < timeout)
        {
            try
            {
                if ((await http.GetAsync(url + "/health")).IsSuccessStatusCode) return true;
            }
            catch { /* not listening yet */ }
            await Task.Delay(500);
        }
        return false;
    }

    private static async Task<int> Main(string[] args)
    {
        // e2e/StartupFault/bin/<config>/net10.0 → repo root
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        var bin = Path.Combine(root, "bin", "Debug", "net10.0");
        var exe = args.Length > 0
            ? Path.GetFullPath(args[0])
            : Path.Combine(bin, OperatingSystem.IsWindows() ? "agent.exe" : "agent");
        Console.WriteLine($"agent exe : {exe}");
        if (!File.Exists(exe))
        {
            Console.WriteLine("FAIL: agent not found — build the DEBUG configuration or pass its path");
            return 1;
        }
        if (PortBusy(Port))
        {
            Console.WriteLine($"FAIL: port {Port} is busy — stop the other agent instance");
            return 1;
        }

        var url = $"http://127.0.0.1:{Port}";
        var arguments = $"--headless --no-update --SkipIndexingOnStartup true --prod --Urls {url}";
        Process? first = null;
        try
        {
            first = Start(exe, bin, arguments, out var firstOutput);
            var healthy = await WaitForHealthAsync(url, TimeSpan.FromSeconds(120));
            Check($"first instance answers /health on {Port}", healthy);
            if (!healthy)
            {
                lock (firstOutput) Console.WriteLine(firstOutput);
                return 1;
            }

            using var second = Start(exe, bin, arguments, out var secondOutput);
            var exited = second.WaitForExit(90_000);
            Check("second instance exits instead of hanging", exited);
            if (!exited)
            {
                second.Kill(entireProcessTree: true);
                return 1;
            }
            second.WaitForExit(); // flush the asynchronous redirected streams

            string output;
            lock (secondOutput) output = secondOutput.ToString();
            Check("second instance exits with code 1", second.ExitCode == 1, $"exit {second.ExitCode}");
            Check("message says the address is already in use",
                output.Contains("already in use", StringComparison.OrdinalIgnoreCase));
            Check("no Win32Exception crash report",
                !output.Contains("Win32Exception", StringComparison.OrdinalIgnoreCase)
                && !output.Contains("Unhandled exception", StringComparison.OrdinalIgnoreCase));
            if (_fail > 0)
            {
                Console.WriteLine("--- second instance output ---");
                Console.WriteLine(output);
            }
        }
        finally
        {
            if (first != null)
            {
                try
                {
                    if (!first.HasExited) first.Kill(entireProcessTree: true);
                    first.WaitForExit(10_000);
                }
                catch { /* already gone */ }
                first.Dispose();
            }
        }

        Console.WriteLine($"StartupFault: {_pass} passed, {_fail} failed");
        return _fail == 0 ? 0 : 1;
    }
}
