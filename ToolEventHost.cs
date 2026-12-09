using System.Diagnostics;
using System.Globalization;
using System.IO.Enumeration;
using AIOrchestrator;
using Microsoft.Extensions.Configuration;

// ═══════════════════════════════════════════════════════════════════════
//  ToolEventHost — a tool touched a file, an external app or script runs
//
//  Tools report every file operation on AIOrchestrator.FileEvents (created, modified,
//  deleted, renamed, moved, copied). This host subscribes once at startup and, for each
//  event that matches a handler in appsettings.json "FileEvents:Handlers", launches the
//  configured command with the event fields as arguments.
//
//  A handler may filter by tool (the requested feature), by change kind and by file name;
//  an empty filter matches everything. The command never blocks the tool that reported the
//  event: it is started and forgotten, and its output is written to the app log.
// ═══════════════════════════════════════════════════════════════════════

internal static class ToolEventHost
{
    private static readonly object Sync = new();
    private static Handler[] _handlers = [];

    /// <summary>
    /// Reads the handler table and subscribes to the event bus. Called once, before the server
    /// starts; a missing or empty section simply leaves the bus without listeners.
    /// </summary>
    public static void Start(IConfiguration configuration)
    {
        var section = configuration.GetSection("FileEvents");
        if (!(section.GetValue<bool?>("Enabled") ?? true))
        {
            Log.LogStep("FileEvents: disabled by configuration");
            return;
        }

        var handlers = new List<Handler>();
        foreach (var item in section.GetSection("Handlers").GetChildren())
        {
            var handler = Handler.From(item);
            if (handler == null) continue;
            handlers.Add(handler);
        }
        _handlers = handlers.ToArray();
        if (_handlers.Length == 0) return;

        FileEvents.Raised += OnFileEvent;
        Log.LogStep($"FileEvents: {_handlers.Length} handler(s) active — "
            + string.Join(", ", _handlers.Select(h => h.Name)));
    }

    private static void OnFileEvent(ToolFileEvent evt)
    {
        var handlers = _handlers;
        if (handlers.Length == 0) return;
        foreach (var handler in handlers)
        {
            try
            {
                if (handler.Matches(evt)) Launch(handler, evt);
            }
            catch (Exception ex)
            {
                Log.LogStep($"FileEvents: handler '{handler.Name}' failed on {evt.HostPath} — {ex.Message}");
            }
        }
    }

    private static void Launch(Handler handler, ToolFileEvent evt)
    {
        var arguments = handler.Arguments.Length > 0
            ? Handler.Substitute(handler.Arguments, evt)
            : Handler.Substitute(Handler.DefaultArguments, evt);
        var (file, args) = Handler.CommandLine(handler.Command, arguments);

        var start = new ProcessStartInfo(file)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var arg in SplitArguments(args)) start.ArgumentList.Add(arg);
        if (handler.WorkingDirectory.Length > 0) start.WorkingDirectory = handler.WorkingDirectory;

        Log.LogStep($"FileEvents: '{handler.Name}' runs for {evt.Tool} {evt.Change} {evt.HostPath}");
        var process = new Process { StartInfo = start, EnableRaisingEvents = true };
        // The child's output goes to the app log: inheriting the console would garble the TUI.
        process.OutputDataReceived += (_, e) => { if (e.Data != null) Log.LogStep($"[{handler.Name}] {e.Data}"); };
        process.ErrorDataReceived += (_, e) => { if (e.Data != null) Log.LogStep($"[{handler.Name}] {e.Data}"); };
        if (!handler.WaitForExit)
        {
            // Subscribed BEFORE the start: a command that exits immediately would otherwise race
            // the subscription and never release its handle.
            process.Exited += (_, _) => { try { process.Dispose(); } catch { } };
        }
        if (!process.Start())
        {
            Log.LogStep($"FileEvents: '{handler.Name}' could not start '{file}'");
            process.Dispose();
            return;
        }
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        if (!handler.WaitForExit) return;
        if (!process.WaitForExit(handler.TimeoutSeconds * 1000))
            Log.LogStep($"FileEvents: '{handler.Name}' still running after {handler.TimeoutSeconds}s");
        else if (process.ExitCode != 0)
            Log.LogStep($"FileEvents: '{handler.Name}' exited with code {process.ExitCode}");
        process.Dispose();
    }

    /// <summary>
    /// Splits a template into arguments: double quotes group a value, a backslash escapes the
    /// next character inside quotes (the same rule a Windows command line uses, minus the
    /// quoting the OS would re-add — the values are already substituted here).
    /// </summary>
    private static IEnumerable<string> SplitArguments(string text)
    {
        var current = new System.Text.StringBuilder();
        var quoted = false;
        var any = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c == '\\' && quoted && i + 1 < text.Length && text[i + 1] == '"')
            {
                current.Append('"');
                i++;
                continue;
            }
            if (c == '"') { quoted = !quoted; any = true; continue; }
            if (!quoted && char.IsWhiteSpace(c))
            {
                if (any) { yield return current.ToString(); current.Clear(); any = false; }
                continue;
            }
            current.Append(c);
            any = true;
        }
        if (any) yield return current.ToString();
    }

    /// <summary>One configured "FileEvents:Handlers" entry.</summary>
    private sealed record Handler(
        string Name,
        string Tool,
        FileChangeKind[] Changes,
        string PathPattern,
        string Command,
        string Arguments,
        string WorkingDirectory,
        bool WaitForExit,
        int TimeoutSeconds)
    {
        /// <summary>Used when the entry does not spell its own argument template.</summary>
        internal const string DefaultArguments =
            "--tool \"{tool}\" --action \"{action}\" --path \"{path}\"";

        internal static Handler? From(IConfigurationSection section)
        {
            var command = section["Command"] ?? "";
            if (command.Length == 0)
            {
                Log.LogStep($"FileEvents: handler '{section["Name"] ?? section.Key}' has no Command — skipped");
                return null;
            }
            var changes = section.GetSection("Changes").GetChildren()
                .Select(c => c.Value ?? "")
                .Where(v => v.Length > 0)
                .Select(v => Enum.TryParse<FileChangeKind>(v, true, out var kind) ? kind : (FileChangeKind?)null)
                .Where(k => k != null)
                .Select(k => k!.Value)
                .ToArray();
            return new Handler(
                Name: section["Name"] ?? section.Key,
                Tool: section["Tool"] ?? "",
                Changes: changes,
                PathPattern: section["PathPattern"] ?? "",
                Command: command,
                Arguments: section["Arguments"] ?? "",
                WorkingDirectory: section["WorkingDirectory"] ?? "",
                WaitForExit: section.GetValue<bool?>("WaitForExit") ?? false,
                TimeoutSeconds: section.GetValue<int?>("TimeoutSeconds") ?? 600);
        }

        internal bool Matches(ToolFileEvent evt)
        {
            if (Tool.Length > 0 && Tool != "*" && !Tool.Equals(evt.Tool, StringComparison.OrdinalIgnoreCase)) return false;
            if (Changes.Length > 0 && !Changes.Contains(evt.Change)) return false;
            if (PathPattern.Length > 0
                && !FileSystemName.MatchesSimpleExpression(PathPattern, Path.GetFileName(evt.HostPath), true))
                return false;
            return true;
        }

        /// <summary>Replaces every placeholder with the event field. Only the quote is escaped:
        /// a Windows path keeps its single backslashes, which the splitter copies verbatim.</summary>
        internal static string Substitute(string template, ToolFileEvent evt)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["tool"] = evt.Tool,
                ["action"] = evt.Change.ToString(),
                ["path"] = evt.HostPath,
                ["agentPath"] = evt.AgentPath,
                ["name"] = Path.GetFileName(evt.HostPath),
                ["targetPath"] = evt.TargetPath ?? "",
                ["size"] = (evt.SizeBytes ?? 0).ToString(CultureInfo.InvariantCulture),
                ["time"] = evt.At.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture),
                ["details"] = evt.Details ?? "",
            };
            var result = new System.Text.StringBuilder(template.Length + 64);
            for (var i = 0; i < template.Length; i++)
            {
                if (template[i] != '{') { result.Append(template[i]); continue; }
                var end = template.IndexOf('}', i + 1);
                if (end < 0) { result.Append(template[i]); continue; }
                var key = template[(i + 1)..end];
                if (!values.TryGetValue(key, out var value)) { result.Append(template[i]); continue; }
                result.Append(value.Replace("\"", "\\\""));
                i = end;
            }
            return result.ToString();
        }

        /// <summary>Runs a script through its interpreter; a plain executable runs as it is.</summary>
        internal static (string File, string Arguments) CommandLine(string command, string arguments)
        {
            var ext = Path.GetExtension(command).ToLowerInvariant();
            return ext switch
            {
                ".ps1" => ("powershell", $"-NoProfile -ExecutionPolicy Bypass -File \"{command}\" {arguments}"),
                ".bat" or ".cmd" => ("cmd.exe", $"/c \"{command}\" {arguments}"),
                ".sh" => ("bash", $"\"{command}\" {arguments}"),
                ".py" => ("python", $"\"{command}\" {arguments}"),
                _ => (command, arguments),
            };
        }
    }
}
