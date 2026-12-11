# Background mode — out of the way, one click to come back

`agent --background` starts AgentBridge with no window in the way. The app keeps working
exactly as usual — the server answers, the scheduled tasks run, the agent keeps its tools —
and a small icon in the system toolbar brings it back when you want to look.

This is the mode the **automatic start** uses, so a reboot never puts a console window on
your desktop. On Windows the window is hidden as soon as the process starts, not when the
interface is ready: waiting for the interface left it on screen for the whole startup (5 to
13 s, measured).

## Where the icon is

| System | The icon lives in | A click |
|---|---|---|
| Windows | the notification area, next to the clock (it may sit under the `^` arrow) | restores the terminal window |
| Linux | the system tray / panel (StatusNotifierItem) | restores the window, or opens a terminal with the interface |
| macOS | the **Dock** | brings the app back, like any other application |

On Windows the icon is the application's own — the one Explorer shows for `agent.exe` — so it
is recognisable among the other notification-area entries. The same restore also answers to
**Ctrl+Alt+F12** (or Ctrl+Shift+F12, Alt+F12 if another program already owns the first
combination), because a hidden console receives no keyboard input at all.

On Linux the icon needs `libayatana-appindicator3` (installed by default on Ubuntu and
Fedora, where GNOME shows tray icons through the AppIndicator extension). When the desktop
cannot show it, the window stays reachable from the taskbar entry instead and the log says
why — the app is never left without a way back.

On macOS a console program cannot own a menu-bar item, so the app is hidden as a whole and
the Dock icon is the way back — the same gesture every Mac application uses.

## Hiding it yourself

**F12** hides the window at any time, in any mode, and the icon brings it back. F12 again
after a restore hides it again.

## The automatic start

Settings → General → **Auto-start** starts AgentBridge this way at every boot:

- **Windows** — a Task Scheduler task at logon, running `agent.exe --background`.
- **Linux** — an entry in the desktop session's autostart folder
  (`~/.config/autostart/agentbridge.desktop`), which is the only place that runs the app
  inside the session where a tray icon can exist. Inside a Flatpak the packaging provides it.
- **macOS** — the launchd service, which runs without a desktop session: the server keeps
  working and the interface is reached with `agent --tui` in a terminal.

## When there is no window at all

A start without a console (the Linux session entry) runs the server alone: the tray icon
then opens a terminal window running the interface, which attaches to the server already
running instead of starting a second one.

## What it never does

Background mode changes nothing about the agent: same documents folder, same tools, same
scheduled tasks, same API on `http://localhost:5290`. It only decides whether the terminal
window is visible.
