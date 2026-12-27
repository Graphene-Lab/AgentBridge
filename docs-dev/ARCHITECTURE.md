# AgentBridge — architecture & operations

## What it is

AgentBridge is a .NET 10 web application that hosts the **AIOrchestrator** library
(which is a library, not directly executable) and exposes its chat pipeline through standard
**OpenAI-compatible REST endpoints**, plus a small set of **documented proprietary
extensions** for the features that have no OpenAI equivalent (voice speech, LLM switching,
platform capabilities). Any OpenAI SDK, script or standalone client — such as
[Giraffe AI](../GiraffeAI/index.html) — can drive the AI agents without modification.

## Why it exists

- **AIOffice** uses the agents in-process (Blazor Server UI + Voice panel) — no HTTP layer needed.
- **Standalone clients** (a plain HTML file, a Python/curl script, an OpenAI SDK) have no
  access to that in-process pipeline. AgentBridge gives them the same agents through
  `POST /v1/chat/completions`, plus a file-upload flow for attachments, text-to-speech,
  speech recognition (Windows) and on-the-fly LLM switching.

```
Standalone client ──HTTP──▶ AgentBridge (this project)
                                 │  hosts (references)
                                 ▼
                          AIOrchestrator (AgentHarness)
                                 │
                                 ▼
              LLM (DeepSeekBridge / DeepSeek / Z.ai / Gemini / Ollama / ExLlamaV2)
              + agent tools (WebTool, FileTool, DocumentTool, SpreadsheetTool, EMailTool)
              + Kokoro neural TTS (in-process) + VoiceAgent.Win (Windows STT)
```

## Launch modes

| Mode | How |
|---|---|
| Terminal UI (default) | `agent` / `dotnet run` — the UI opens when the console is interactive |
| Background | `agent --background` — the terminal window is hidden at startup; the tray icon (Windows, Linux) or the Dock (macOS) restores it |
| Server only | `agent --headless` (or `--no-gui`) — plain server console for scripts/CI |
| Force UI | `agent --tui` — falls back to server-only when the console is not interactive |

When the UI starts while another instance already owns the port, it connects to
that instance instead of failing (useful to attach a UI to a running service).

**Background mode** (`WindowMinimizer.cs`, `LinuxTrayIndicator.cs`, `DesktopAutoStart.cs`) is
also what the automatic start uses: `SystemExtra.Util.SetAutoStart(true, arguments: "--background")`
writes the Windows logon task with that argument, and on Linux the desktop session's autostart
entry replaces the systemd system service — a system service has no display and no session bus,
so a tray icon could never appear there. Without a console (that entry) the app runs the server
alone and the tray opens a terminal with `agent --tui`, which attaches to the running server.
The Linux tray is a StatusNotifierItem driven through `libayatana-appindicator3` + GTK on a
dedicated thread; every failure (missing library, headless session) is logged and leaves the
taskbar entry as the way back.

On Windows the hide is two steps, because the console window exists before `Main` runs:
`Program.cs` sets the console title and calls `WindowMinimizer.HideConsoleNow()` before the
server starts, then the TUI hides again once it owns the screen — that second call is what
creates the tray icon and the global hotkey, and it finds the window already hidden and adopts
it. Hiding only after the first draw left the window on screen for the whole startup (measured
2026-12-12: 5 s, 13 s, once 105 s). `FindConsoleWindow` skips conhost's `PseudoConsoleWindow`
helper — it reports itself visible while nothing is on screen — and locates the real window of
Windows Terminal / VS by the console title, so the hide acts on the window the user sees. If
the tray icon and the hotkey both fail, the window is shown again: a hidden console with no way
back is never left behind.

## Tool file events (external apps and scripts)

Every tool reports what it does to a file on `AIOrchestrator.FileEvents` (`FileEvents.cs` in the
engine): tool name, `FileChangeKind` (Created, Modified, Deleted, Renamed, Moved, Copied), host
path, agent path, target path, size, timestamp, optional details. The bus is static because the
plugin tools are loaded into this process and share the engine assembly — one subscription covers
every tool.

`ToolEventHost.cs` subscribes at startup and launches the handlers from `appsettings.json`
`FileEvents:Handlers`: a handler filters by tool (the requested feature), by change kinds and by
file-name pattern, and its `Arguments` template receives the event fields as placeholders
(`{tool} {action} {path} {agentPath} {name} {targetPath} {size} {time} {details}`). The command is
started hidden and forgotten (its output goes to the app log) so a handler can never block or
break the tool that reported. The obligation for tool authors lives in
`AIOrchestrator/API/AGENT_TOOLS_GUIDE.md` ("File-change events") and in `API/TOOL_CHECKLIST.md`.
User documentation: [docs/events.md](../docs/events.md).

## Installers and launchers (tool apps)

Every installer that ships a tool plugin (OdooTool, FreeCADTool, future tools) must leave the
user in the **single-agent** configuration: AgentBridge with the plugin active, plus the target
application running. The launcher icon starts both and opens the **assistant chat** served by
AgentBridge at `/OfficeManager`; it does not open the application alone, and it does not open
the application's login page instead of the chat (the issue #7 regression). The application URL
and login are printed so its UI can be opened to watch the result. The rationale — local
GPU/VRAM is shared, so parallel agents do not scale like a datacenter — and the full checklist
are in **[INSTALLER-CONTRACT.md](INSTALLER-CONTRACT.md)**.

## Release and DEBUG coexistence (resource conflicts)

**Release and DEBUG builds are designed to coexist on the same machine.** The installed
release keeps the documented default ports; a DEBUG build automatically shifts its own
defaults so the two never fight for the same resource. The shift happens in `Program.cs`
at configuration load and applies only when the effective value is still the release
default — an explicit override (CLI `--Urls` / `--Sip:ListenPort`, `ASPNETCORE_URLS`, a
hand-edited `appsettings.json`) always wins:

| Resource | Release default | DEBUG default | Where it lives |
|---|---|---|---|
| HTTP server (`Urls`) | `http://localhost:5290` | `http://localhost:5291` | AgentBridge `Program.cs` (config shift, `#if DEBUG`) |
| SIP (`Sip:ListenPort`) | `5060` | `6071` | AgentBridge `Program.cs` (config shift, `#if DEBUG`) |
| Puppet TCP (TUI automation tests) | — never compiled in | `5292` | AgentBridge `Program.cs` (`#if DEBUG` listener) |
| WebTool CDP browser port | `9222` | `9223` | AIOrchestrator `API/WebTool.cs` (`CdpPort`) |
| WebTool persistent browser profile | `%TEMP%\aioffice_webtool_session` | `%TEMP%\aioffice_webtool_session_9223` | AIOrchestrator `API/WebTool.cs` |

What this means for the user-visible flows:

- A second instance no longer silently attaches to the running one (TUI mode, breakpoints
  never fired) nor fails with a bind exception (`--headless` mode): each instance hosts its
  own server and the launching instance's TUI attaches to itself.
- The clients the TUI launches follow the launching instance automatically, because they
  derive the URL from the same `urls` configuration value that drives the bind (Tui.cs
  `_serverUrl`): `/officemanager` opens `{serverUrl}/OfficeManager` (served by that same
  server) and the Giraffe web client is told that instance's `/v1/chat/completions`
  endpoint.

The IDE debug profiles below are no longer required (the DEBUG default already shifts), but
they stay valid — explicit flags always win — and document the scheme:

| IDE | File | How it launches |
|---|---|---|
| Visual Studio | `Properties/launchSettings.json` | F5 → `applicationUrl: http://localhost:5291` + `--Sip:ListenPort 6071` |
| VS Code | `.vscode/launch.json` + `.vscode/tasks.json` | Run and Debug → "AgentBridge (Debug ports)" → `--Urls http://localhost:5291 --Sip:ListenPort 6071` |

Manual equivalent:

```
agent.exe --Urls http://localhost:5291 --Sip:ListenPort 6071
```

Note: `%LocalAppData%\agent\` runtime files (`sipstate.json`, `setup.json`) are shared
between all instances on the machine — the SIP PIN lockout state is machine-wide by design.
A development run uses `%LocalAppData%\agent-dev\` instead (see below).

## Development mode (debugger attached)

A development run must not touch the real installation's configuration, documents, schedules or
services. `Program.cs` configures `AIOrchestrator.DevMode` at the very start, before
`AppConfig.Initialize()` and before anything reads a path:

- the mode is **on when the app runs under a debugger** (`Debugger.IsAttached` — F5 in the IDE,
  `source = debugger attached`); a normal start is production, also of a Debug build;
- `AGENTBRIDGE_DEV=1|0` and `--dev` / `--prod` override;
- `AGENTBRIDGE_DEV_LOOPS=1` or `--dev-loops` allows the background loops in development mode.

| What | Production | Development mode |
|---|---|---|
| Persistent config (`AppConfig.PersistentDir`) | `<app>\PersistentData\` | `<app>\PersistentData\dev\` (own appsettings, providers, toolset, tools, telegram, rag_settings, tool settings files) |
| App-data files (`AppConfig.AppDataDir`: setup.json, sipstate.json, auto-update state) | `%LocalAppData%\agent\` | `%LocalAppData%\agent-dev\` |
| Default sandbox (`Setup.DocumentsPath`) | OS Documents | `Documents\.agent-dev\` (own TaskStore, own `/.phonemission`) |
| Background loops (`BackgroundLoops.Start`: email poll, task scheduler, plugin polls) | start | do not start (logged), unless `AGENTBRIDGE_DEV_LOOPS=1` / `--dev-loops` |
| Tasks (`TaskSchedulerService`, `TaskSchedulerTool`) | every due task runs; persisted schedules re-armed | only tasks created in this run run (`DevMode.CreatedThisRun`); persisted schedules are loaded in the dev store but not armed |
| Auto-update, web-client update, crash and malfunction reports | on | off |
| PhoneMissionTool LAN discovery (mDNS) | on | off — only an explicitly configured address works |
| Visible sign | — | TUI window title ends with `— DEV`; `/status` has the "mode" line; startup prints `Development mode ON (source): config …, sandbox …, background loops …` |

The code paths are the same as production: the differences are guards at the boundaries
(paths in `AppConfig`/`Setup`, `BackgroundLoops.Start`, `TaskSchedulerService.Tick`,
`TaskSchedulerTool`, `PhoneMissionDiscovery.Find`). Hosts that never call `DevMode.Configure`
(AIOffice) keep the production behaviour. The e2e harnesses that launch `agent.exe` (TuiSmoke, CliFlags, StartupFault, SipSmoke,
ProviderSwitchPuppet, TuiPanelsPuppet) pass `--prod`: they check the real configuration of the
machine (providers in `PersistentData`), not the isolated development mode.
Rules and the engine-side table: AIOrchestrator `docs-dev/ARCHITECTURE.md` "Development mode
(`AIOrchestrator.DevMode`)".

## Configuration

Configuration files are user-editable and live under **`<app folder>\PersistentData\`**
(`appsettings.json`, `providers.json`, `telegram.json` + `telegram.session`, `tools.json`,
and the TUI's agent tool-set `toolset.json`) —
never next to the executable (single-directory rule, see "Where files live" below and
RELEASE-CHECKLIST.md). `AppConfig.Initialize()` seeds the default `appsettings.json` and
migrates legacy root files on the first run; every key is overridable from the command line.

`appsettings.json` (under `PersistentData\`):

```json
{
  "Logging": { ... },
  "AllowedHosts": "*",
  "Urls": "http://localhost:5290",
  "SkipIndexingOnStartup": false,
  "LLM": {
    "Provider": "DeepSeekBridge",
    "Anonymize": false
  },
  "Voice": {
    "ExePath": ""
  },
  "Sip": {
    "Enabled": false,
    "ListenPort": 5060,
    "Registrar": "",
    "Username": "",
    "Password": "",
    "AnswerMode": "pin",
    "Pin": "12345",
    "MaxPinAttempts": 3,
    "LockoutHours": 24,
    "AllowedCallers": [],
    "Agent": "default-agent",
    "Lang": "",
    "SttExePath": "",
    "RtpPortRange": ""
  }
}
```

| Key | Values | Description |
|---|---|---|
| `LLM:Provider` | `Ollama`, `DeepSeek`, `DeepSeekBridge`, `Zai`, `Gemini`, `ExllamaV2`, ... | **Default** LLM provider for the `AgentHarness`. The provider in use can be switched per-request / per-session — see [LLM switching](API.md#llm-switching-the-pilot-endpoint). |
| `LLM:Anonymize` | `true` / `false` | NameOrKey anonymization (see AIOrchestrator docs). |
| `SkipIndexingOnStartup` | `true` / `false` | Skip the DocumentsPath index build/refresh + file watcher at startup (debug/dev). |
| `AutoUpdate:Enabled` | `true` / `false` | Automatic update check at startup (default `true`). Overridden by the CLI `--no-update` flag and the TUI **Help → Auto-Update** menu — see [autoupdate.md](autoupdate.md). |
| `Voice:ExePath` | path | Path to `AIOffice.VoiceAgent.Win.exe` for `POST /v1/voice/listen`. Empty (default) = the `voiceagent\` folder next to the server executable — see [Build / assets](#build--assets) for where it comes from in development vs. releases. |
| `Sip:*` | see [sip.md](../docs/sip.md) | SIP telephony: auto-answer + PIN gate, outgoing calls, voice conversation over RTP (whisper STT + Kokoro TTS). |
| `Urls` | e.g. `http://localhost:5290` | Kestrel listening address. |

Every key is overridable from the command line (`--LLM:Provider Zai`, `--SkipIndexingOnStartup true`, `--Voice:ExePath ...`, `--Sip:Enabled true`); run `--help` for the list.

### Telegram chat medium (`telegram.json`)

Telegram is a **text-chat client medium** — like the TUI and the HTML client, not like SIP.
A private message (text and/or file attachments) is handed to the agent through a per-user
chat session and the reply (text + attachments) is sent back to the same chat. There is no
audio: the Telegram Client API has no audio-call support, so Telegram adds **no
`IAudioMedia` and no `VoiceConversation`** — the media list stays **SIP (phone calls)** and
**Voice (desktop microphone)**. The transport is
[WTelegramClient](https://github.com/wiz0u/WTelegramClient) **4.4.8** (userbot, MTProto).

Configuration lives in its own file, **`telegram.json` under `PersistentData\`** — separate
from `appsettings.json`, and **never touched by updates** (single-directory rule — see
[RELEASING.md](RELEASING.md#what-an-update-must-never-touch--the-file-storage-tiers)). The
`.session` file (Telegram auth) lives in the same folder. Keys: `Enabled`, `ApiId`,
`ApiHash`, `PhoneNumber`, `SessionPath`, `AllowedUsers`,
`Agent` (see [docs/telegram.md](../docs/telegram.md)). When `Enabled=true` the bridge **starts in
the background at boot** — a pending first login (verification code / 2FA password) never
blocks the boot; the TUI `/telegram` command drives status, config, the pending-login code
and the allow-list **in-process** (the bridge exposes **no HTTP endpoints** — Telegram is a
chat client, not a web client, so nothing about it travels over HTTP).

**Access control (closed by default).** Only `AllowedUsers` entries (numeric ids/@usernames)
may talk. An unlisted user who sends the **shared external-client access PIN** (`Sip:Pin`,
set once from the TUI with `/sip config set Pin`) is enrolled into the allow-list and
welcomed with the same "How can I help you?" used after a SIP login, as text
(`SipBridge.SubmitClientPin` → shared `PinAuthGate`: one attempt/lockout budget across SIP
and Telegram, lockout persisted in the app-data `sipstate.json`). No PIN configured → the
allow-list is the only way in.

### LLM providers & API keys

LLM providers are defined in **`providers.json` under `PersistentData\`** (the same file the
AIOrchestrator library ships — embedded factory default as fallback; `ProviderConfigs.ConfigDirectory`
redirects the library to `PersistentData\` for this host, other hosts keep the default next to
the executable). Each entry carries its own **`ApiKey`** field: the **single source of truth**
for keys. `Setup.ApiKey` resolves the active provider's key from here; the legacy per-provider
`Setup` properties are honored only as a fallback when a provider config has no key.

- **Cloud providers** (DeepSeek, Z.ai, Gemini, Anthropic, …) require `ApiKey` — sent as
  `Authorization: Bearer` (OpenAI/Anthropic) or in the query string (Gemini).
- **Local providers are keyless by design**: any provider whose `BaseAddress` is on loopback
  (`localhost` / `127.0.0.1`) is treated as keyless regardless of name — a dynamically added
  Ollama/ExLlamaV2/DeepSeekBridge entry works out of the box.
- Keys are edited via the TUI **provider dialog** (`/setup` → Edit, masked field), the
  AIOffice Settings panel, or directly in the file. `providers.json` is **never touched by
  updates** (single-directory rule — see [autoupdate.md](autoupdate.md)), so keys survive
  every update.
- The Z.ai key also enables the image OCR pipeline (`ZaiOcrConverter` reads the `Zai` entry's
  key).

Full field reference: the AIOrchestrator `docs/providers-config.md`.

> **⚠️ Startup indexing**: the server indexes `DocumentsPath` at startup (minutes on large
> folders). When the feature under test does **not** need document searches, start with
> `--SkipIndexingOnStartup true`.

> **The application's own folders are never indexed** (`RagDocumentProcessor.IsAppRuntimePath`).
> `logs/`, `PersistentData/` and the installation folder are runtime state, not user documents, so
> they are skipped in `OnFileEvent`/`OnRenamed`/`UpdateVector` and pruned whole from the file walk —
> they are never even descended into. When the archive root *is* the installation folder (a portable
> install) only `logs/` and `PersistentData/` are skipped, so a portable install still indexes. This
> closes the self-sustaining loop of issue #108: indexing wrote a log line, the watcher saw the log
> change, queued another index pass, forever. Two bounds sit behind it for machine-generated content:
> `MaxMultiWordNameOrKeyRun` (8 words) and `MaxNameOrKeyElementsPerDocument` (4000 elements).
> `RagDocumentProcessor.VerboseSearchDiagnostics` prints one line per rejected candidate — turn it on
> only to debug why a specific search returns nothing, and expect a very large log; it must stay
> `false` in normal use.

## Where files live (storage tiers)

Persisted files are split into **three tiers**; every update mechanism (release archives,
future auto-updater) may only replace the distribution tier. The full rule table is in
[RELEASING.md](RELEASING.md#what-an-update-must-never-touch--the-file-storage-tiers);
summary:

- **User-editable configuration — the single-directory rule** — `<app folder>\PersistentData\`
  holds EVERY file the user edits or the app persists that must survive updates:
  `appsettings.json`, `providers.json`, `telegram.json` + `telegram.session`, `tools.json`,
  `rag_settings.json`. Never overwritten by updates; legacy root copies are migrated there by
  `AppConfig.Initialize()` on first run (in DEBUG the app refuses to start while a config json
  still sits next to the executable — `AppConfig.GuardNoStrayRootJson`).
- **Application data & secrets** — the OS app-data folder in a subfolder named after the
  running executable: `%LocalAppData%\agent\setup.json` on Windows (`~/.local/share/agent`
  on Linux, `~/Library/Application Support/agent` on macOS). SMTP/IMAP credentials,
  DPAPI-encrypted on Windows, plus `autoupdate.json`, `crashreport.json`, `sipstate.json`.
  Outside the app folder, so updates never touch it. (LLM API keys are **not** here: they
  live per-provider in `providers.json` — see the AIOrchestrator `docs/providers-config.md`;
  the legacy key fields of `setup.json` remain only as a fallback.)
- **Distribution content** — everything else next to the executable (what the archive
  ships): `agent(.exe)`, `agent.xml`, `voices/`, `kokoro.onnx`, `assets/`, `Lingua/`
  (SearchPioneer.Lingua language models), `.playwright/`,
  `docs/`, `Tools/`, `voiceagent/` (Windows), the SDK-generated `agent.staticwebassets.endpoints.json`. Replaced on
  every update with **no exceptions and no whitelist** — user config is never in the
  archive, so replacing the distribution tier cannot touch it. All `.json` at the archive
  root are generated content and must be overwritten. The automatic updater implements
  these rules — see [autoupdate.md](autoupdate.md).

Ephemeral runtime files (TTS WAVs) go to the OS temp folder (`%TEMP%`) and are never part of
an update. The Giraffe web GUI client is installed next to the executable (a
`GiraffeAIWebClient` folder, not in the source tree) from the client's GitHub release and
kept at the latest version — see [WebClientUpdater.cs](../WebClientUpdater.cs).

## Build / assets

The project references `KokoroSharp` (ships `voices/` + `voices-zh/` to the output; the
phonemizer is the pure-managed MisakiSharp since 0.8.4 — no espeak-ng binaries) and needs
`kokoro.onnx` (~325 MB, not tracked in git). The build target `DownloadKokoroModel` provides
it automatically: copy from the sibling `AIOffice.VoiceAgent.Win` build output if present,
else `curl` from GitHub. TTS returns 501 until the model is present. The native ONNX Runtime
engine (per-RID) comes from the explicit `Microsoft.ML.OnnxRuntime` reference — KokoroSharp
only pulls the managed wrapper.

On Windows, if the sibling `AIOffice.VoiceAgent.Win` build output exists, the target
`CopyVoiceAgentOutput` copies the whole VoiceAgent (exe + voices + espeak + model + runtime
deps) into the `voiceagent\` subfolder next to the server, enabling `POST /v1/voice/listen`
out of the box. This is the **development** rule: the release pipeline downloads the
VoiceAgent.Win release from the public `Graphene-Lab/AIOffice.VoiceAgent.Win` repository,
so **public Windows releases ship the component inside the archive** (same `voiceagent\`
folder — the TUI message and the `voice_unavailable` 501 both point the user at updating
the app, not at files). Without the component the voice endpoint self-reports as
unavailable — copy the exe manually or set `Voice:ExePath`.

## Build & publish

> The **automated** release pipeline (NuGet dependency packages, version scheme,
> `IsPrerelease` gate, sync-all/pre-push hook, wait-for-packages, release.yml) is
> documented in **[RELEASING.md](RELEASING.md)**. The commands below are the manual,
> development-oriented way to build and publish locally.

The executable is named **`agent`** (`agent.exe` on Windows, `agent` on Linux/macOS) — like
`qwen` in Qwen Code. Development:

```bash
dotnet build                      # → bin/Debug/net10.0/agent(.exe)
dotnet run --project AgentBridge.csproj            # terminal UI + server
dotnet run --project AgentBridge.csproj -- --headless   # server only
```

Production single-file (self-contained, no .NET install needed on the target):

```bash
# Windows
dotnet publish AgentBridge.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
# Linux server
dotnet publish AgentBridge.csproj -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true
```

The produced `agent.exe` / `agent` starts the **terminal UI by default and keeps
answering API calls** — run it on a server with `--headless` (optionally under
systemd) so only the HTTP API is exposed.

> **Assets stay next to the executable.** Single-file bundles the managed code; the
> Kokoro TTS voices (`voices/`, `kokoro.onnx` ~325 MB) and, on Windows, the
> `AIOffice.VoiceAgent.Win.exe` voice bridge (in the `voiceagent\` subfolder) are
> **published alongside** (never embedded — that would bloat the exe by hundreds of MB).
> Keep the whole publish folder together and run `agent` from it. On Windows the publish
> copies the sibling VoiceAgent output automatically into `voiceagent\`
> (`CopyVoiceAgentOutput` also runs on Publish); release archives are produced the same
> way, with the VoiceAgent.Win release downloaded in CI.

## Agent sets & tool policy

> **Design decision (2026-08-27, issue #2), implemented in the following release.** The
> preset table in `AgentTools.cs` is the static form of a three-level tool policy. The
> model is config-driven so new plugins need no code change and users cannot accidentally
> cripple the agent. Implemented: per-tool config (`tools.json` under `PersistentData\`,
> "unspecified ⇒ ON"), the dynamic `all-files` preset, core tools appended to every preset
> and locked in the TUI picker. Not implemented (future hardening): server-side
> enforcement — an explicit API `tools` list can still omit the core tools (documented
> bypass, option (a) in the issue discussion).

### Tool levels

| Level | Tools | Default | Changeable from the TUI? |
|---|---|---|---|
| **Core** (always-on) | `FileTool`, `GitTool`, `TaskSchedulerTool` | Always ON | No — locked (separate read-only line in the picker, not toggleable) |
| **Class A** (our plugins) | `DocumentTool`, `SpreadsheetTool`, `PresentationTool`, `OfficeSupportTool`, ... | ON at first start (rule below) | Yes (per-tool config) |
| **Class B** (vendored engine behind our adapter) | `OfficeTool` | OFF unless enabled | Yes (per-tool config) |

**Core tools are architectural primitives.** `FileTool`, `GitTool` and `TaskSchedulerTool`
live in the AIOrchestrator assembly (not in the `Tools/` plugin folder) and other tools
depend on them: `FileTool` is the sandbox search/read surface (FileSearch, AnswerQuery,
GetDirectoryTree); `GitTool` owns rollback and versioning — plugins snapshot through
`GitSupport` (AGENT_TOOLS_GUIDE: "Rollback lives in the shared GitTool");
`TaskSchedulerTool` owns scheduled automated task chats (timers + JSON persistence in
`/.taskscheduler`, run logs in `/.taskscheduler/logs`). Removing them would cripple the
tools that rely on them, so they are locked ON and changeable only by editing the config
file directly.

**Default-state rule — "unspecified ⇒ ON".** The per-tool config file records only
deviations: a tool present at first start without an explicit status is ON. This makes
hot-added plugins (PluginUpdater, dynamic `Tools/` discovery) work immediately — zero
code, zero user action — and prevents the "the plugin does not activate" support ticket.

**Why OfficeTool (class B) defaults OFF:**
1. **Domain overlap** — OfficeTool covers DOCX/XLSX/PPTX, duplicating `DocumentTool`
   (Word) and `SpreadsheetTool` (Excel). Overlapping tools cost tokens (the agent reads
   both skill/help surfaces) and hurt tool-selection reliability. At first start the user
   finds only the class-A tools active, with no overlapping pairs.
2. **Trust/control** — OfficeTool is our adapter around a vendored engine (`officecli`);
   the engine's internals are opaque and regenerated by `update-vendor.ps1`. The adapter
   is fully sandboxed (every filesystem path entry point resolves via `SandboxPath`
   before the engine sees a path; results render through `ToAgent`), so this is a
   trust/control trade-off, not a sandbox hole. Users who want it enable it explicitly.

> PPTX is still covered with OfficeTool OFF: `PresentationTool` builds HTML decks (no
> PowerPoint needed, browser + F11 fullscreen) and does **not** overlap OfficeTool's real
> `.pptx` editing — they are complementary.

**The "all-files" preset is dynamic, not a fixed list** — it resolves to *core tools +
every class-A plugin present (default ON) − class-B tools (default OFF)*, so new class-A
plugins join it automatically. The token cost of a large catalog (~155 methods in the
full set, re-sent into the system prompt on every agent iteration) is paid only by users
who choose the all-in-one preset; the narrow presets (`web-agent`, `email-agent`, ...)
remain for focused tasks and small models. Any custom combination remains possible via
the additive `tools` field (API) and the `/tools` checklist (TUI).

**A disabled tool does not exist for the agent.** The rule is stricter than "it is refused when
called": whatever `AgentTools` resolves is what `BuildToolCatalog` turns into the catalog, and the
catalog is the only source of tool names the model is shown. A plugin that is OFF — in
`tools.json`, in the `/tools` checklist, or by class-B default — is therefore absent from the
system prompt: it costs zero tokens on every turn, and the model cannot name it, let alone call
it. It cannot enable one either: no tool in the catalog writes the tool policy — `tools.json`
lives under `PersistentData\`, outside the sandbox root — so the choice belongs to the user (TUI
`/tools`, `tools.json`, API `tools` field) and to nobody else. No block listing the
installed-but-inactive tools is injected into the prompt (the
`InactiveToolsHint` helper was removed after
[Graphene-Lab/OfficeTool#1](https://github.com/Graphene-Lab/OfficeTool/issues/1), where the agent
tried `OfficeTool.create_docx` on a machine where that plugin was OFF, got a 404, and repeated the
attempt across iterations). This is deliberate and it is the whole point: a tool the user turned
off is not a candidate the agent may propose, and it has no way to turn it back on. The only place
a disabled plugin is listed is the `/tools` checklist, where the **user** sees it.

### Tool setup — `/toolsetup` and the unconfigured-tool warning

A plugin tool that needs a manual configuration (an address, a token, a credential) declares it
through `AIOrchestrator.API.IToolSetup` (`IsConfigured`, `SetupStatus`, `GetSetupQuestions`,
`ApplySetup`); a pairing flow that shows a QR code keeps `IToolQrSetup`; a tool may implement both
(PhoneMissionTool: connection via `IToolSetup`, Team To Do pairing via `IToolQrSetup`). The TUI
`/toolsetup` (`Tui.ToolSetupAsync`) lists the enabled tools that implement either interface, labels
them `ok` (green) or `to be configured` (amber), opens one form with the `IToolSetup` questions
(secret fields masked, URL checked by the host, `ApplySetup` errors kept in the dialog so the
answers can be fixed) and shows the QR code of `IToolQrSetup`; the list reopens after each action so
the label follows the new state. At startup — and after a tool-set change — `WarnUnconfiguredTools`
adds a red note naming the active tools whose `IsConfigured` is false and points at `/toolsetup`;
it never blocks and never opens a dialog. The settings file belongs to the tool (host
`PersistentData\<Tool>.json` or the sandbox) and survives updates.

### Lean orchestrator — system tools in front, plugins behind a subagent

> **Design decision (2026-09-18), on top of the policy above.** The token cost of the large
> catalog described in the previous paragraph is now paid *only when the work needs it*. The
> host splits what a preset resolves to: the **system tools** stay on the orchestrator, the
> **plugin tools** move behind a subagent (`AgentTools.SplitForOrchestration`, called at every
> `ExecuteAction` site — HTTP chat, OpenAI-compatible endpoint, Telegram, SIP voice, Office).
> System tools are the ones compiled into the AIOrchestrator assembly (`FileTool`, `GitTool`,
> `TaskSchedulerTool`, `WebTool`, `EMailTool`); plugin tools arrive from `Tools/`. The class is
> computed, not listed: `type.Assembly == typeof(BaseAgentTool).Assembly`.

Measured with `e2e/OrchestratorSplit` (same agent set, same prompt, twice):

| Agent set | tool catalog per turn — before (flat) | after (lean orchestrator) |
|---|---|---|
| `all-files` (9 plugins) | 146,330 chars | **32,122 chars (−78 %)** |
| `spreadsheet-files` | 46,106 chars | **17,154 chars (−63 %)** |

**Why it pays on this project specifically.** The catalog is part of the byte-stable prompt
prefix, so a 78 % smaller prefix is fewer tokens *and* a smaller KV cache re-fill per turn —
the resource that hurts on a home machine. The system tools stay in front because they answer
the immediate, simple requests (`FileTool` search/read, `GitTool`, scheduled tasks, web, email)
without a delegation round trip; the plugin tools — which exist to **create something complex**
— are exactly the ones worth a subagent. The design rules behind this (and the "no parallel
fan-out" decision) are in `AIOrchestrator/docs-dev/ARCHITECTURE.md` → "Agent Architecture".

- **Not split when there is nothing to delegate**: the split needs at least one **loaded** plugin
  tool. A name that resolves to nothing (a preset listing a plugin this install does not ship) is
  not a tool the subagent could use either, so it never triggers a delegation — the set stays flat.
- **Not split when it would empty the orchestrator**: a set with no system tool of its own (a
  client-pinned `tools` list of plugin names only) keeps the flat behavior. That list is the
  client's explicit choice — the `tools` extension overrides the preset (docs/API.md) — and a
  pure dispatcher would contradict it.
- **The subagent gets the whole resolved set** (system + plugin), so it is self-sufficient and
  never pauses mid-task to read a file; its own catalog is built once per launch into a fresh
  `LLMUtility`, so it costs the orchestrator nothing. It also inherits the run's watch/desktop
  gate, and a background task it starts is queued on the conversation for delivery.
- **One entry point**: `AgentTools.ExecuteSplit(harness, prompt, toolNames, …)` is what every
  textual chat path calls (HTTP chat, OpenAI-compatible endpoint, Telegram, Office), so a new
  path cannot forget the split. The voice path passes both arrays to `VoiceConversation`, which
  owns the streaming loop. Paths OUTSIDE AgentBridge (AIOffice panels, `TaskSchedulerTool`'s
  scheduled chats) run flat: the split is host policy, not a library rule.
- **Switch, not a constant**: `AGENTBRIDGE_ORCHESTRATOR_SPLIT` set to `0`, `false`, `off` or `no`
  (any case) restores the flat single agent without a rebuild — useful to bisect a delegation
  problem. When the variable is absent the choice saved by the terminal UI is used
  (`PersistentData/orchestrator-split.txt`, written by *Settings → Plugin tools behind a
  sub-agent*); with neither present the split is on.
- **Verified end-to-end** against a real LAN model server (a 125B MoE on a Ryzen AI Max+ 395,
  reached through its API-key gateway): the orchestrator's turn-opening call costs **6,151 prompt
  tokens with the split and 15,761 without (−61 % on the same task)**, the catalog drops from
  46,106 to 17,154 chars, and a real client task (create an .xlsx) completed through the subagent
  in both modes. With the kill-switch on, the agent reports that `launch_subagent` does not exist.
  The measured counterweight: each new delegated conversation pays a **cold** prefill of the whole
  set (~15.5 k tokens, ~13 s on that box), which the flat run never pays — the trade the split
  makes, not a hidden cost. `e2e/OrchestratorSplit` prints all three numbers per run.

#### When the split is not worth it

The split trades a delegation round trip for a smaller prompt prefix. That is a good trade when
the catalog is large and a bad one when it is small, and the difference is not marginal:

| Tool set | Same read query, flat | Same read query, split |
|---|---|---|
| 5 tools (File, Web, Git, Odoo, reporter) | **5.7 s** | **300 s (timeout)** |

Measured on 2026-11-14 while running a library of prompts against Odoo: with the split on, the
orchestrator delegated even a plain "list five customers" to the subagent, which opened a
browser, ran its own loop and never returned inside the client's five-minute budget; with the
split off the same sentence was answered in under six seconds. The catalog of five tools is
small enough to keep in front, and the round trip is pure cost.

Rule of thumb: **split when the plugin catalog is large (tens of thousands of characters, many
plugins), keep it flat when the set is small or when a single short question matters more than
the per-turn token count.** The TUI setting exists so this is a decision the operator can take
without an environment variable and without a rebuild.
- **Verified end-to-end** against a real LAN model server (a 125B MoE on a Ryzen AI Max+ 395,
  reached through its API-key gateway): the orchestrator's turn-opening call costs **6,151 prompt
  tokens with the split and 15,761 without (−61 % on the same task)**, the catalog drops from
  46,106 to 17,154 chars, and a real client task (create an .xlsx) completed through the subagent
  in both modes. With the kill-switch on, the agent reports that `launch_subagent` does not exist.
  The measured counterweight: each new delegated conversation pays a **cold** prefill of the whole
  set (~15.5 k tokens, ~13 s on that box), which the flat run never pays — the trade the split
  makes, not a hidden cost. `e2e/OrchestratorSplit` prints all three numbers per run.

## Project layout

| File | Purpose |
|---|---|
| `Program.cs` | All endpoints + helpers (top-level statements) + DTOs + launch-mode selection |
| `Tui.cs` | The Terminal.Gui terminal UI: menu bar, AGENT logo panel, streaming chat panel + input line, status bar, `/` command palette, `@` file palette, shortcuts, mouse |
| `SessionStore.cs` | Multi-turn sessions (orchestrator + history + feature flags; session-backed orchestrators record the conversation to the AIOrchestrator Memory at disposal — idle timeout from `AgentHarness.SuggestedConversationTimeout`; lifecycle events `SessionCreated`/`SessionRemoved` feed the OfficeManager hub). A chat request with an unknown/expired id resumes the conversation on a NEW session — seeded from the resent transcript (`session_resumed: true` in the response) — instead of failing with a 404 |
| `OfficeBridge.cs` | OfficeManager WebSocket hub (`/ws/office`): every agent/subagent instance of this process becomes an employee (spawn/assign/running/method/closed + chat protocol); accepts forwarded events from other processes (`POST /v1/office/events`) |
| `StatelessConversation.cs` | Dynamic transcript-hash correlation for stateless chat requests (no `session_id`): full-transcript SHA-256 → session dictionary, so a third-party client that resends its transcript stays ONE conversation (one employee) instead of a one-shot per message |
| `TtsEngine.cs` | In-process Kokoro TTS (lazy init, WAV synthesis) |
| `VoiceBridge.cs` | VoiceAgent.Win subprocess bridge (one-shot recognition) |
| `TelegramBridge.cs` | Telegram text-chat medium: WTelegramClient 4.4.8 userbot (private-chat → agent session → reply) |
| `SystemLang.cs` | Machine language resolution (two-letter ISO code) |
| `AgentBridge.csproj` | Web SDK, `AssemblyName=agent`, references AIOrchestrator + Terminal.Gui + KokoroSharp, asset targets |
| `AppConfig.cs` | Single persistent-config directory: `PersistentData\` layout, CWD anchoring, legacy-root migration, default-appsettings seed, DEBUG stray-json guard |
| `AGRNT_ascii_art.txt` | Source of the colored `AGENT` wordmark shown in the TUI |
| `appsettings.json` | Repo copy of the DEFAULT user config — embedded and seeded into `PersistentData\` on first run (port, LLM provider, voice path) |
| `telegram.json` | Telegram chat medium config, created under `PersistentData\` at runtime — never part of an update |
| `e2e/` | PowerShell regression harness (33+ tests, requires DeepSeekBridge) |
| `e2e/TuiSmoke/` | ConPTY harness that launches the real TUI, injects keystrokes and asserts the UI (logo, `/model` picker + Esc, chat) |

## Testing

```bash
dotnet build AgentBridge.csproj
```

Smoke: `health` → `models` → upload a CSV → `files/{id}/content` → `DELETE` → chat with
`file_ids` → SSE → create session → multi-turn chat → `control` switch → `audio/speech`.
The offline unit tests for the conversion pipeline live in
`AIOrchestrator/AgentHarness.Tests`.

**Terminal UI smoke (Windows):** `e2e/TuiSmoke` launches the real `agent.exe` in a
pseudoconsole (ConPTY), types `/model`, presses Esc, sends a chat message and asserts the
rendered UI. Requires port 5290 free and the Debug build:

```bash
dotnet run --project e2e\TuiSmoke        # 8 checks; exit 0 = all pass
```

---

See also: [README](../README.md) · [Terminal UI](../docs/TUI.md) · [API reference](../docs/API.md)
