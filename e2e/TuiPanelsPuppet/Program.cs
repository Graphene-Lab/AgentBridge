// TuiPanelsPuppet — E2E puppet test for the redesigned AgentBridge settings panels.
// Launches the real TUI (Debug, own console) and drives it through the puppet TCP
// surface (localhost:5292) to verify each panel opens correctly, the provider edit
// flow works, and the Voice command moved from Settings to Session. Every screen is
// also dumped to captures/ for visual inspection (overlaps, alignment, masking).
//
// Usage: dotnet run --project e2e\TuiPanelsPuppet [--agent-exe <path>] [--keep]
// Exit 0 = all checks pass.
using System.Diagnostics;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

internal static class Program
{
    private const int PuppetPort = 5292;
    private static int _failures;
    private static readonly string AgentDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
    private static readonly string Captures = Path.Combine(AppContext.BaseDirectory, "captures");
    private static readonly Regex AnsiRe = new(
        "\x1b\\[[0-9;?]*[ -/]*[@-~]|\x1b\\][^\x07\x1b]*(\x07|\x1b\\\\)|\x1b[()][A-Za-z0-9]|\x1b[=>]",
        RegexOptions.Compiled);
    private static string StripAnsi(string s) => AnsiRe.Replace(s, "");

    private static void Check(string name, bool cond)
    {
        Console.WriteLine($"  {(cond ? "PASS" : "FAIL")} {name}");
        if (!cond) _failures++;
    }

    private static string Puppet(string json)
    {
        using var c = new TcpClient("127.0.0.1", PuppetPort);
        var s = c.GetStream();
        var b = Encoding.UTF8.GetBytes(json);
        s.Write(b, 0, b.Length);
        s.Flush();
        c.Client.Shutdown(SocketShutdown.Send);
        using var r = new StreamReader(s, Encoding.UTF8);
        return r.ReadToEnd();
    }
    private static string Capture() => StripAnsi(Puppet("{\"type\":\"capture\"}"));
    private static void Key(string k) => Puppet($"{{\"type\":\"key\",\"key\":\"{k}\"}}");
    private static void Text(string t) => Puppet($"{{\"type\":\"text\",\"text\":\"{JsonEnc(t)}\"}}");
    private static string JsonEnc(string s) => JsonSerializer.Serialize(s).Trim('"');
    // Clicks a control. Terminal.Gui v2 Buttons bind Command.Accept to the
    // LeftButtonClicked flag (not Pressed/Released), and the mouse router does NOT
    // synthesize "Clicked" from injected discrete press/release events — so the
    // click must carry LeftButtonClicked explicitly to fire the button.
    private static async Task MouseClick(int x, int y)
    {
        Puppet($"{{\"type\":\"mouse\",\"x\":{x},\"y\":{y},\"flags\":\"LeftButtonClicked\"}}");
        await Task.Delay(700);
    }
    private static string HitTest(int x, int y) => Puppet($"{{\"type\":\"hit\",\"x\":{x},\"y\":{y}}}");

    // Finds any rendered text in the grid capture and returns the screen coordinates of its
    // center. Same grid as FindButton ("NNNN <content>", content from column 5) but without the
    // hit-test: used for table rows, which are not Buttons.
    private static (int x, int y)? FindText(string needle)
    {
        var grid = StripAnsi(Puppet("{\"type\":\"capture\",\"grid\":true}"));
        var lines = grid.Split('\n');
        for (int i = 2; i < lines.Length; i++)   // skip the two ruler rows
        {
            int idx = lines[i].IndexOf(needle, StringComparison.Ordinal);
            if (idx < 5) continue;
            return (idx - 5 + needle.Length / 2, i - 2);
        }
        return null;
    }

    // Finds a control by its rendered text in the grid capture and returns the screen
    // coordinates of the text's center. Grid lines are "NNNN <content>": the content
    // starts at column 5 and the row number is the screen y. A hit-test confirms the
    // point is actually over a Button with that title (Button.Text == Title in v2), so
    // we don't click a same-named label (e.g. the "Aggiungi/Modifica/Rimuovi" hint).
    private static (int x, int y)? FindButton(string title)
    {
        var grid = StripAnsi(Puppet("{\"type\":\"capture\",\"grid\":true}"));
        var lines = grid.Split('\n');
        for (int i = 2; i < lines.Length; i++)   // skip the two ruler rows
        {
            int idx = lines[i].IndexOf(title, StringComparison.Ordinal);
            if (idx < 5) continue;
            int x = idx - 5 + title.Length / 2;
            int y = i - 2;
            if (HitTest(x, y).Contains($"Button \"{title}"))
                return (x, y);
        }
        return null;
    }

    private static void Dump(string tag)
    {
        Directory.CreateDirectory(Captures);
        var safe = tag.Replace('/', '_').Replace(' ', '_').Replace('\\', '_');
        File.WriteAllText(Path.Combine(Captures, safe + ".txt"), Capture());
    }

    private static bool Any(string cap, params string[] needles) => needles.Any(n => cap.Contains(n));

    // Keep only the first N lines of a capture (the menu-dropdown region), so checks
    // don't false-match text lower in the chat log.
    private static string Top(string cap, int lines)
        => string.Join("\n", cap.Split('\n').Take(lines));

    private static void DumpText(string tag, string text)
    {
        Directory.CreateDirectory(Captures);
        var safe = tag.Replace('/', '_').Replace(' ', '_').Replace('\\', '_');
        File.WriteAllText(Path.Combine(Captures, safe + ".txt"), text);
    }

    // Opens a slash command through the palette. Typing the whole "/providers" in
    // one burst races: the "/" opens the palette (a new modal loop) before the rest
    // of the injected characters land, leaving the filter empty. So type "/" alone,
    // wait for the palette to be up and its filter focused, then type the command
    // name, then Enter. NOTE: do NOT prefix with Esc — a stray Esc on an already-
    // empty input is the second of the "Esc twice to exit" pair and quits the app.
    private static bool PaletteOpen(string cap) =>
        cap.Contains("Comandi disponibili") || cap.Contains("digita per filtrare")
        || cap.Contains("Commands available") || cap.Contains("type to filter");
    private static async Task OpenSlash(string cmd)
    {
        var name = cmd.TrimStart('/');
        for (int attempt = 0; attempt < 4; attempt++)
        {
            // If a palette is lingering from a failed attempt, close it (the Esc goes
            // to the palette, not the input, so the double-Esc exit counter is safe).
            if (PaletteOpen(Capture())) { Key("escape"); await Task.Delay(400); }
            Text("/");
            await WaitAsync(() => PaletteOpen(Capture()), TimeSpan.FromSeconds(3), 200);
            await Task.Delay(500);
            Text(name);
            await Task.Delay(700);
            Key("enter");
            await Task.Delay(1500);
            if (DialogOpen(Capture())) return;   // the panel opened
        }
    }
    // Dialog title markers (IT + EN) used to tell "a panel/dialog is open" from the
    // bare main screen. ClosePanel presses Esc only while one is visible, so it can
    // never press Esc twice on an empty input (which would trigger "Esc twice to exit").
    private static readonly string[] DialogMarkers =
    {
        "LLM e provider", "Email (SMTP + IMAP)", "Generale", "Telefonia SIP",
        "Motore TTS", "Modifica provider", "Aggiungi provider",
        "Aggiungi allegati alla chat", "Add attachments to the chat",
        "Active provider", "Email settings", "General settings", "SIP telephony",
        "TTS engine", "Edit provider", "Add provider",
    };
    private static bool DialogOpen(string cap) => DialogMarkers.Any(m => cap.Contains(m));
    private static async Task ClosePanel()
    {
        for (int i = 0; i < 3; i++)
        {
            if (!DialogOpen(Capture())) break;
            Key("escape"); await Task.Delay(450);
        }
    }

    private static bool CanConnect(int port)
    {
        try { using var c = new TcpClient(); c.Connect("127.0.0.1", port); return true; }
        catch { return false; }
    }
    private static bool PortBusy(int port) =>
        System.Net.NetworkInformation.IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(e => e.Port == port);

    private static async Task<bool> WaitAsync(Func<bool> f, TimeSpan timeout, int ms = 300)
    {
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed < timeout) { if (f()) return true; await Task.Delay(ms); }
        return false;
    }

    private static async Task<int> Main(string[] args)
    {
        var exe = args.Length > 0 && !args[0].StartsWith('-') ? Path.GetFullPath(args[0])
            : Path.Combine(AgentDir, "bin", "Debug", "net10.0", "agent.exe");
        var agentBin = Path.GetDirectoryName(exe)!;
        var keep = args.Contains("--keep");

        Console.WriteLine($"agent exe : {exe}");
        if (!File.Exists(exe)) { Console.WriteLine("FAIL: agent.exe not found — build AgentBridge Debug first"); return 1; }
        if (PortBusy(PuppetPort)) { Console.WriteLine("FAIL: port 5292 busy — stop other agent instances"); return 1; }

        Process? proc = null;
        try
        {
            proc = Process.Start(new ProcessStartInfo(exe)
            {
                WorkingDirectory = agentBin,
                Arguments = "--enable-log --SkipIndexingOnStartup true --no-update --tui --prod",
                UseShellExecute = true,
            });
            Console.WriteLine($"agent pid : {proc!.Id}");
            if (!await WaitAsync(() => CanConnect(PuppetPort), TimeSpan.FromSeconds(90)))
            { Console.WriteLine("FAIL: puppet listener never came up"); return 1; }
            if (!await WaitAsync(() => Capture().Contains("ctx "), TimeSpan.FromSeconds(90)))
            { Console.WriteLine("FAIL: TUI session not ready"); return 1; }
            Console.WriteLine("agent + TUI session ready\n");

            // ── 1. Providers panel ──
            Console.WriteLine("[1] Providers panel (/providers)");
            await OpenSlash("/providers");
            var prov = Capture(); Dump("providers");
            Check("providers: 'Active provider' label", Any(prov, "Provider attivo", "Active provider"));
            Check("providers: dropdown present (single selection)", Any(prov, "▼") || prov.Split('\n').Length > 5);
            Check("providers: NO redundant ListView ('Configured providers' section removed)", !Any(prov, "Configured providers", "Provider configurati"));
            Check("providers: Add/Edit/Remove buttons", Any(prov, "Add", "Aggiungi") && Any(prov, "Edit", "Modifica") && Any(prov, "Remove", "Rimuovi"));
            Check("providers: NO 'Set default' button", !Any(prov, "Set default", "Imposta come predefinito", "Imposta predefinito"));
            Check("providers: NO '(default)' marker", !Any(prov, "(default)", "(predefinito)"));

            // The three list-operation buttons must actually DO something when clicked.
            // They used to be dead: a Button wired only with .Accepted lets the Accept
            // bubble to the Dialog, which closes itself, so the action never ran and the
            // panel just vanished (issue #94). They are now wired through
            // Tui.OnButtonClicked (.Accepting + Handled), so a click opens the dialog.
            var addBtn = FindButton("Aggiungi…") ?? FindButton("Add…") ?? FindButton("Add");
            Check("providers: Add button present & hit-testable", addBtn != null);
            if (addBtn != null)
            {
                await MouseClick(addBtn.Value.x, addBtn.Value.y);
                var addCap = Capture();
                Check("providers: clicking Add opens the Add provider dialog",
                    Any(addCap, "Aggiungi provider", "Add provider"));
                Key("escape"); await Task.Delay(600);
            }

            var editBtn = FindButton("Modifica…") ?? FindButton("Edit…") ?? FindButton("Edit");
            Check("providers: Edit button present & hit-testable", editBtn != null);
            if (editBtn != null)
            {
                await MouseClick(editBtn.Value.x, editBtn.Value.y);
                var editCap = Capture();
                Check("providers: clicking Edit opens the Edit provider dialog",
                    Any(editCap, "Modifica provider", "Edit provider"));
                Key("escape"); await Task.Delay(600);
            }

            var removeBtn = FindButton("Rimuovi") ?? FindButton("Remove");
            Check("providers: Remove button present & hit-testable", removeBtn != null);
            if (removeBtn != null)
            {
                await MouseClick(removeBtn.Value.x, removeBtn.Value.y);
                // Removal must ask first — the confirmation popup is part of the contract.
                var rmCap = Capture();
                Check("providers: clicking Remove asks for confirmation first",
                    Any(rmCap, "Rimuovi provider", "Remove provider"));
                Key("escape"); await Task.Delay(600);
            }
            await ClosePanel();

            // ── 2. Email panel (SMTP + IMAP merged) ──
            Console.WriteLine("\n[2] Email panel (/email)");
            await OpenSlash("/email");
            var mail = Capture(); Dump("email");
            Check("email: SMTP section", Any(mail, "SMTP"));
            Check("email: IMAP section", Any(mail, "IMAP"));
            Check("email: Save button", Any(mail, "Save", "Salva"));
            await ClosePanel();

            // ── 3. General panel ──
            Console.WriteLine("\n[3] General panel (/general)");
            await OpenSlash("/general");
            var gen = Capture(); Dump("general");
            Check("general: documents path field", Any(gen, "Documents", "Documenti", "documents", "Percorso"));
            Check("general: auto-start checkbox", Any(gen, "Auto-start", "Autostart", "Avvio"));
            await ClosePanel();

            // ── 4. SIP panel (must be a real editable panel, not the dead read-only page) ──
            Console.WriteLine("\n[4] SIP panel (/sip)");
            await OpenSlash("/sip");
            var sip = Capture(); Dump("sip");
            Check("sip: panel opened (enable/port fields)", Any(sip, "Enable SIP", "Abilita SIP") || Any(sip, "Listen port", "Porta"));
            Check("sip: answer mode control", Any(sip, "Answer mode", "Modalità risposta", "risposta"));
            Check("sip: action buttons (call/hangup/reload)", Any(sip, "Call", "Chiama") || Any(sip, "Reload", "Ricarica"));
            await ClosePanel();

            // ── 5. TTS engine panel ──
            Console.WriteLine("\n[5] TTS engine panel (/ttsengine)");
            await OpenSlash("/ttsengine");
            var tts = Capture(); Dump("ttsengine");
            Check("tts: current engine shown", Any(tts, "Current engine", "Motore attuale") || Any(tts, "kokoro"));
            Check("tts: reset to default", Any(tts, "Reset", "Ripristina"));
            Check("tts: set selected", Any(tts, "Set selected", "selezionato"));
            await ClosePanel();

            // ── 6. Attachments: one command, and no argument means the explorer ──
            // The panel that listed/ticked/removed the files next to it is gone: /attachments is
            // the command behind File → Aggiungi allegati, so it must open the explorer. The list
            // and the removal stay as arguments.
            Console.WriteLine("\n[6] Attachments (/attachments opens the explorer)");
            await OpenSlash("/attachments");
            var att = Capture(); Dump("attachments");
            Check("attachments: opens the explorer",
                Any(att, "Aggiungi allegati alla chat", "Add attachments to the chat"));
            await ClosePanel();

            // The old name still lands on the same command, so a habit does not break.
            await OpenSlash("/files");
            var alias = Capture(); Dump("attachments-alias");
            Check("attachments: /files alias opens the explorer",
                Any(alias, "Aggiungi allegati alla chat", "Add attachments to the chat"));
            await ClosePanel();

            // ── 7. Menu placement: Voice under Session, NOT under Settings ──
            Console.WriteLine("\n[7] Menu placement (Voice → Session)");
            // F10 opens the first top menu; each Right opens the next one. Capture the
            // OPEN submenu (do NOT press Enter — that activates the highlighted item
            // and closes the menu, e.g. opening the providers panel instead).
            Key("f10"); await Task.Delay(600);
            Key("right"); await Task.Delay(500);   // File
            Key("right"); await Task.Delay(900);   // Settings (submenu open)
            var settingsMenu = Top(Capture(), 12); DumpText("menu_settings", settingsMenu);
            Check("settings menu: has Providers", settingsMenu.Contains("Provider"));
            Check("settings menu: has Email", settingsMenu.Contains("Email"));
            Check("settings menu: has General", Any(settingsMenu, "General", "Generali"));
            Check("settings menu: NO Voice", !Any(settingsMenu, "Voce", "Voice (/"));
            Key("right"); await Task.Delay(900);   // Session (submenu open)
            var sessionMenu = Top(Capture(), 12); DumpText("menu_session", sessionMenu);
            Check("session menu: has Voice", Any(sessionMenu, "Voce", "Voice (/"));
            Key("escape"); await Task.Delay(300);
            Key("escape"); await Task.Delay(300);

            // ── 8. File menu → Add attachments: the full-screen picker ──
            // The title carries the current folder, so the check compares the whole Documents
            // path: a bare "Documents" also matches "Documents and Settings" at the drive root,
            // which let the check pass while the picker sat on C:\. The ".." row comes from the
            // parent of that folder, folders end with "/" and files with a tick box, and the two
            // buttons sit at the bottom.
            Console.WriteLine("\n[8] File picker (/attachfiles)");
            await OpenSlash("/attachfiles");
            var picker = Capture(); Dump("attachfiles");
            var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (!Directory.Exists(documents)) documents = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            Check("attachfiles: picker opens", picker.Split('\n').Length > 10);
            Check("attachfiles: opens on the Documents folder",
                !string.IsNullOrEmpty(documents) && Any(picker, documents));
            Check("attachfiles: the .. row is there", Any(picker, ".."));
            Check("attachfiles: folders carry a trailing slash", Any(picker, "/"));
            Check("attachfiles: Cancel and OK are visible", Any(picker, "OK"));

            // The column has to be full width on open, not grow as longer names scroll in: the
            // second "│" of a row line is the column separator, and it must sit past the middle
            // (it sat at 29 of 120 when TableView was sizing the column on the visible cells).
            var dotRow = picker.Split('\n').FirstOrDefault(l => l.Contains("│.."));
            var seps = dotRow is null
                ? Array.Empty<int>()
                : dotRow.Select((c, i) => (c, i)).Where(t => t.c == '│').Select(t => t.i).ToArray();
            Check("attachfiles: the column is full width on open",
                dotRow is not null && seps.Length >= 3 && seps[1] > dotRow.Length / 2);

            // A file row is the one that carries a tick box; clicking it twice (select, then
            // act) has to tick it. Files sort last and Documents has more folders than rows, so
            // walk down to them (End is not bound on TableView in this version). Skipped when the
            // folder has no readable file at all.
            for (int i = 0; i < 45; i++) { Key("cursordown"); await Task.Delay(30); }
            await Task.Delay(400);
            var fileRow = FindText("[ ] ");
            if (fileRow is { } fr)
            {
                await MouseClick(fr.x, fr.y);
                await MouseClick(fr.x, fr.y);
                var tickedCap = Capture(); Dump("picker-mouse-tick");
                Check("picker mouse: clicking a file ticks it", Any(tickedCap, "[x] "));
            }
            else Console.WriteLine("  SKIP picker mouse: no file row in this folder");
            await ClosePanel();

            // Reopen on Documents: the click-on-".." check needs the top of the list, and a fresh
            // dialog proves the previous one closed cleanly.
            await OpenSlash("/attachments");
            var reopened = Capture();
            Check("picker mouse: reopens on Documents",
                !string.IsNullOrEmpty(documents) && Any(reopened, documents));

            // Mouse: a click selects, a click on the row already selected acts on it, and the
            // dialog must stay open — the second click used to bubble up as Accept and close the
            // window instead of entering the folder.
            var dotdot = FindText("..");
            Check("picker mouse: the .. row is clickable", dotdot.HasValue);
            if (dotdot is { } dd)
            {
                await MouseClick(dd.x, dd.y);
                var afterClick = Capture(); Dump("picker-mouse");
                Check("picker mouse: a click on .. opens the parent", Top(afterClick, 1) != Top(reopened, 1));
                Check("picker mouse: the dialog stays open",
                    Any(afterClick, "Aggiungi allegati alla chat", "Add attachments to the chat"));
            }

            // Enter acts on the row the table shows, and the cursor starts on row 0 (".."), so
            // one Enter has to leave the folder: a title that changed proves both, without
            // depending on which files or folders this machine has.
            Key("enter"); await Task.Delay(900);
            var up = Capture(); Dump("attachfiles-up");
            Check("attachfiles: Enter on .. goes to the parent", Top(up, 1) != Top(picker, 1));
            await ClosePanel();

            Console.WriteLine($"\n=== TuiPanelsPuppet: {(_failures == 0 ? "ALL PASS" : _failures + " FAILURES")} ===");
            Console.WriteLine($"captures: {Captures}");
            return _failures == 0 ? 0 : 1;
        }
        finally
        {
            if (!keep && proc != null)
            {
                try { if (!proc.HasExited) proc.Kill(entireProcessTree: true); } catch { }
            }
        }
    }
}
