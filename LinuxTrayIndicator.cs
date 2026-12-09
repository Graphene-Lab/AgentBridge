using System.Runtime.InteropServices;
using AIOrchestrator;

// ═══════════════════════════════════════════════════════════════════════
//  LinuxTrayIndicator — the AgentBridge icon in the desktop's system tray
//
//  The TUI owns no window and a headless run owns no console at all, so on Linux the way
//  back into the app is a StatusNotifierItem (AppIndicator) in the panel: one menu item
//  that calls the supplied action. GTK must be driven from a single thread, so the whole
//  toolkit lives on a dedicated background thread started on demand.
//
//  Everything here is best-effort by design: a missing library, a headless session or a
//  desktop without tray support leaves the app exactly as it was (the log records why) —
//  a convenience icon must never be the reason the app fails to start.
// ═══════════════════════════════════════════════════════════════════════

/// <summary>A system-tray icon that invokes one action when the user clicks its item.</summary>
internal sealed class LinuxTrayIndicator : IDisposable
{
    private static readonly string[] AppIndicatorLibs =
    {
        "libayatana-appindicator3.so.1", "libayatana-appindicator3.so",
        "libappindicator3.so.1", "libappindicator3.so",
    };
    private static readonly string[] GtkLibs = { "libgtk-3.so.0", "libgtk-3.so" };

    private readonly Action _activate;
    private readonly ManualResetEventSlim _ready = new(false);
    private volatile bool _shown;
    private Thread? _thread;
    private IntPtr _indicator;

    private LinuxTrayIndicator(Action activate) => _activate = activate;

    /// <summary>
    /// Starts the icon. Returns null when the desktop cannot show one (no GTK, no AppIndicator
    /// library, no session bus): the caller then keeps whatever surface it already had.
    /// </summary>
    public static LinuxTrayIndicator? Start(Action activate)
    {
        var indicator = new LinuxTrayIndicator(activate);
        indicator._thread = new Thread(indicator.Run)
        {
            IsBackground = true,
            Name = "AgentBridge tray icon",
        };
        indicator._thread.Start();
        if (!indicator._ready.Wait(TimeSpan.FromSeconds(5)) || !indicator._shown)
        {
            Log.LogStep("Tray icon unavailable: no GTK/AppIndicator tray on this desktop");
            indicator.Dispose();
            return null;
        }
        Log.LogStep("Tray icon shown (click restores AgentBridge)", monitor: true);
        return indicator;
    }

    private void Run()
    {
        try
        {
            if (!Native.TryLoad()) return;
            if (!Native.GtkInitCheck()) { Log.LogStep("Tray icon unavailable: GTK could not open a display"); return; }

            _indicator = Native.AppIndicatorNew("agentbridge", IconPath(), 0);
            if (_indicator == IntPtr.Zero) { Log.LogStep("Tray icon unavailable: app_indicator_new failed"); return; }

            Native.AppIndicatorSetTitle(_indicator, "AgentBridge");
            Native.AppIndicatorSetIconFull(_indicator, IconPath(), "AgentBridge");

            var menu = Native.GtkMenuNew();
            // The app name is the label: it is a proper noun and needs no translation.
            var item = Native.GtkMenuItemNewWithLabel("AgentBridge");
            Native.GtkMenuShellAppend(menu, item);
            Native.GtkWidgetShowAll(menu);
            Native.SignalConnect(item, "activate", OnActivate, IntPtr.Zero);
            Native.AppIndicatorSetMenu(_indicator, menu);
            Native.AppIndicatorSetStatus(_indicator, 1);   // APP_INDICATOR_STATUS_ACTIVE

            _shown = true;
            _ready.Set();
            Native.GtkMain();   // owns this thread for the life of the process
        }
        catch (Exception ex)
        {
            Log.LogStep($"Tray icon thread failed: {ex.Message}");
        }
        finally
        {
            _ready.Set();
        }
    }

    // Clicking the menu item runs on the GTK thread; the action itself is the caller's.
    private void OnActivate(IntPtr widget, IntPtr data)
    {
        try { _activate(); }
        catch (Exception ex) { Log.LogStep($"Tray restore callback failed: {ex.Message}"); }
    }

    /// <summary>The app icon when the install carries it, else a standard theme icon.</summary>
    private static string IconPath()
    {
        foreach (var candidate in new[]
                 {
                     Path.Combine(AppContext.BaseDirectory, "branding", "agentbridge.png"),
                     Path.Combine(AppContext.BaseDirectory, "assets", "agentbridge.png"),
                 })
            if (File.Exists(candidate)) return candidate;
        return "applications-system";
    }

    /// <summary>Stops the icon. The GTK loop dies with the process, so this only detaches it.</summary>
    public void Dispose()
    {
        try { if (_indicator != IntPtr.Zero) Native.AppIndicatorSetStatus(_indicator, 0); }   // PASSIVE
        catch { }
        _indicator = IntPtr.Zero;
    }

    /// <summary>Opens a terminal window running the TUI against the server already running.</summary>
    internal static void OpenTerminalTui()
    {
        var exe = Environment.ProcessPath ?? "agent";
        var terminals = new (string Exe, string[] Args)[]
        {
            ("x-terminal-emulator", new[] { "-e", exe, "--tui" }),
            ("gnome-terminal", new[] { "--", exe, "--tui" }),
            ("konsole", new[] { "-e", exe, "--tui" }),
            ("xfce4-terminal", new[] { "-x", exe, "--tui" }),
            ("mate-terminal", new[] { "-x", exe, "--tui" }),
            ("xterm", new[] { "-e", exe, "--tui" }),
        };
        foreach (var (terminal, arguments) in terminals)
        {
            try
            {
                var start = new System.Diagnostics.ProcessStartInfo(terminal)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                };
                foreach (var argument in arguments) start.ArgumentList.Add(argument);
                using var process = System.Diagnostics.Process.Start(start);
                if (process != null)
                {
                    Log.LogStep($"Terminal UI opened in {terminal}");
                    return;
                }
            }
            catch { }
        }
        Log.LogStep("No terminal emulator found — the terminal UI cannot be opened");
    }

    private static class Native
    {
        internal delegate void ActivateCallback(IntPtr widget, IntPtr data);

        private static IntPtr _gtk;
        private static IntPtr _appIndicator;
        private static ActivateCallback? _activateCallback;   // rooted: GTK holds a raw pointer

        internal static bool TryLoad()
        {
            foreach (var name in GtkLibs)
                if (System.Runtime.InteropServices.NativeLibrary.TryLoad(name, out _gtk)) break;
            if (_gtk == IntPtr.Zero) { Log.LogStep("Tray icon unavailable: libgtk-3 not found"); return false; }
            foreach (var name in AppIndicatorLibs)
                if (System.Runtime.InteropServices.NativeLibrary.TryLoad(name, out _appIndicator)) break;
            if (_appIndicator == IntPtr.Zero) { Log.LogStep("Tray icon unavailable: libayatana-appindicator3 not found"); return false; }
            return true;
        }

        private static T Export<T>(IntPtr library, string name) where T : Delegate
        {
            var address = System.Runtime.InteropServices.NativeLibrary.GetExport(library, name);
            return Marshal.GetDelegateForFunctionPointer<T>(address);
        }

        internal static bool GtkInitCheck() => Export<GtkInitCheckFn>(_gtk, "gtk_init_check")(IntPtr.Zero, IntPtr.Zero) != 0;

        internal static IntPtr AppIndicatorNew(string id, string iconName, int category)
            => Export<AppIndicatorNewFn>(_appIndicator, "app_indicator_new")(id, iconName, category);

        internal static void AppIndicatorSetStatus(IntPtr indicator, int status)
            => Export<IntPtrIntFn>(_appIndicator, "app_indicator_set_status")(indicator, status);

        internal static void AppIndicatorSetTitle(IntPtr indicator, string title)
            => Export<IntPtrStrFn>(_appIndicator, "app_indicator_set_title")(indicator, title);

        internal static void AppIndicatorSetIconFull(IntPtr indicator, string icon, string description)
            => Export<IntPtrStrStrFn>(_appIndicator, "app_indicator_set_icon_full")(indicator, icon, description);

        internal static void AppIndicatorSetMenu(IntPtr indicator, IntPtr menu)
            => Export<IntPtrIntPtrFn>(_appIndicator, "app_indicator_set_menu")(indicator, menu);

        internal static IntPtr GtkMenuNew() => Export<IntPtrVoidReturnFn>(_gtk, "gtk_menu_new")();
        internal static IntPtr GtkMenuItemNewWithLabel(string label) => Export<StrToIntPtrFn>(_gtk, "gtk_menu_item_new_with_label")(label);
        internal static void GtkMenuShellAppend(IntPtr menu, IntPtr item) => Export<IntPtrIntPtrFn>(_gtk, "gtk_menu_shell_append")(menu, item);
        internal static void GtkWidgetShowAll(IntPtr widget) => Export<IntPtrVoidFn>(_gtk, "gtk_widget_show_all")(widget);
        internal static void GtkMain() => Export<VoidFn>(_gtk, "gtk_main")();

        internal static void SignalConnect(IntPtr instance, string signal, ActivateCallback callback, IntPtr data)
        {
            _activateCallback = callback;
            Export<SignalConnectFn>(_gtk, "g_signal_connect_data")(
                instance, signal, Marshal.GetFunctionPointerForDelegate(callback), data, IntPtr.Zero, 0);
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int GtkInitCheckFn(IntPtr argc, IntPtr argv);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr AppIndicatorNewFn(string id, string iconName, int category);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void IntPtrIntFn(IntPtr target, int value);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void IntPtrStrFn(IntPtr target, string value);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void IntPtrStrStrFn(IntPtr target, string first, string second);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void IntPtrIntPtrFn(IntPtr target, IntPtr value);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void IntPtrVoidFn(IntPtr target);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr IntPtrVoidReturnFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr StrToIntPtrFn(string value);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void VoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate ulong SignalConnectFn(IntPtr instance, string signal, IntPtr callback, IntPtr data, IntPtr destroy, int flags);
    }
}
