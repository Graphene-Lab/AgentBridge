using AIOrchestrator;

// ═══════════════════════════════════════════════════════════════════════
//  DesktopAutoStart — start AgentBridge with the user's desktop session (Linux)
//
//  The autostart of SystemExtra on Linux installs a systemd SYSTEM service: it runs as
//  root before anyone logs in, which is right for a server and wrong for an app whose way
//  back is a tray icon — a service has no display and no session bus, so the icon could
//  never appear. The desktop's own autostart folder is the mechanism that runs the app
//  inside the session, where the panel is.
//
//  The entry starts the app with --background: no terminal window, the tray icon is the way
//  in, and its click opens a terminal running the TUI against the server already running.
// ═══════════════════════════════════════════════════════════════════════

/// <summary>The freedesktop autostart entry that launches AgentBridge with the session.</summary>
internal static class DesktopAutoStart
{
    private static string EntryPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config", "autostart", "agentbridge.desktop");

    /// <summary>
    /// Creates (or removes) the session autostart entry. Silent and best-effort: a missing
    /// folder or a read-only home only costs the automatic start, never the app.
    /// </summary>
    /// <param name="enabled">True writes the entry, false deletes it.</param>
    /// <param name="arguments">Command line for the started instance.</param>
    public static void Set(bool enabled, string arguments)
    {
        if (!OperatingSystem.IsLinux()) return;
        // Inside a Flatpak the host runs the exported app, not this path: the packaging owns
        // its autostart entry (see docs-dev/LINUX-DISTRIBUTION.md).
        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("FLATPAK_ID"))) return;

        try
        {
            var path = EntryPath;
            if (!enabled)
            {
                if (File.Exists(path)) File.Delete(path);
                return;
            }
            var exe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exe)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path,
                "[Desktop Entry]\n"
                + "Type=Application\n"
                + "Name=AgentBridge\n"
                + "Comment=Your AI assistant, in the background\n"
                + $"Exec=\"{exe}\" {arguments}\n"
                + "Terminal=false\n"
                + "X-GNOME-Autostart-enabled=true\n");
            Log.LogStep($"Desktop autostart entry written: {path}");
        }
        catch (Exception ex)
        {
            Log.LogStep($"Desktop autostart entry not written: {ex.Message}");
        }
    }
}
