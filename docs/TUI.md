# AgentBridge Terminal UI — user guide

The console app of AgentBridge is an interactive terminal UI built on
[Terminal.Gui](https://github.com/tui-cs/Terminal.Gui) (v2, instance-based API),
modelled on [Qwen Code](https://github.com/QwenLM/qwen-code)'s TUI: a menu bar,
an AGENT logo panel, a streaming chat panel with an input line at the bottom, a
status bar, `/` slash commands with a **filterable command palette**, `@` file
attachments, keyboard shortcuts, mouse support and online help — while the HTTP
server keeps serving every other client on the same port. **CLI and API are the
same conversation**: messages you send from the UI go through the exact same
`POST /v1/chat/completions` endpoint that OpenAI-compatible clients use, while MCP
clients can control the same runtime via `POST /mcp`, so both can drive the agents
at the same time (the UI holds one session; other
clients create their own).

## How Qwen Code's TUI works (the model we followed)

Qwen Code is a terminal-based agentic coding tool: you launch `qwen` in a
project and get a persistent TUI where:

- a **bottom input field** accepts plain-language prompts; a small **status
  line** shows the model/provider and context usage;
- typing **`/`** opens a **slash-command palette** — a contextual help list
  (name + one-line description per command) that **filters as you type**;
  Enter runs the highlighted command, Tab completes it, Esc closes it;
- **`@`** opens file/context completion;
- a rich **keyboard-shortcut layer** covers editing (Ctrl+A/E/U/K/W, word
  jumps), history (Up/Down, Ctrl+R reverse search), Ctrl+C cancel, Ctrl+L
  clear screen, `?` shortcuts overlay, Tab ghost-text completion;
- **`/model`** switches the LLM on the fly, `/help` shows the command docs,
  `/docs` opens the online documentation in the browser;
- agent replies **stream** into the conversation and can be cancelled.

## What AgentBridge does better

| Qwen Code | AgentBridge (this app) |
|---|---|
| TUI is the only front-end | TUI **and** the OpenAI-compatible API simultaneously, same process — any SDK/script can keep driving the agents while you chat |
| Model switch is provider-side | `/model` switches LLM **with a context-window guard** — the server refuses (409) when the conversation overflows the target provider's window and explains why |
| Mouse: scroll + click | native cross-platform mouse (Terminal.Gui): **wheel** scrolls the conversation and menus, **click** positions the input cursor or selects a list row, **double-click** runs the selected item |
| Menus | pickers are drawn inside the TUI layout — **Esc always cancels** (`/model`, `/tools`, `/attach`) with a clean screen, no residue |
| No voice | `/voice` — dictation from the server microphone (Windows), `/tts` — Kokoro neural TTS speaks the replies and plays the WAV |
| File completion via `@` | `@` palette of **uploaded** files (server-side `/v1/files`), `/attachments add <path>` uploads and attaches; attachments ride along as `file_ids` |
| Status shows context | status bar also shows **history tokens / context window** and TTS/mic availability; the **tools** (readable names, e.g. `File, Web, Git`) are listed on the entry-point line at the top of the chat |
| Status page shows tokens | menu **Agent → Status** reports the token usage the provider reported for the last turn and for the whole session (prompt, completion, cached, provider calls). A provider that reports no usage shows `none` rather than a zero, so a guess is never mistaken for a measurement |
| `/docs` opens docs site | `/docs` opens **this project's** online README; `/help` lists commands, shortcuts, API endpoints and links |
| — | `/tools` opens the tools checklist (presets + individual tools), `/features` toggles feature flags, `/health` pings the server, `/retry` resends the last prompt, `/web` opens the auto-connected web client |

## Menu bar

The top menu bar has six menus (labels follow the UI language):

| Menu | Items |
|---|---|
| **Chat** | New Chat (`Ctrl+N`) · Clear History (`Ctrl+L`) · TTS (`/tts`) · Commands (`/…`) · Retry Last (`Ctrl+Y`) · Exit (`Ctrl+Q`) |
| **File** | Files (`/files`) · Attach (`/attach`) |
| **Settings** (IT: *Impostazioni*) | LLM & Provider (`/providers`) · Email (SMTP + IMAP) (`/email`) · General (`/general`) · Tools (`/tools`) · Tool store (`/store`) · Scheduled tasks (`/taskscheduler`) · TTS Engine (`/ttsengine`) · SIP (`/sip`) · Telegram (`/telegram`) |
| **Session** (IT: *Sessione*) | LLM Model (`/model`) · Voice (`/voice`) · Session Features (`/features`) · Tool setup (`/toolsetup`) · Status (`/status`) · Health (`/health`) |
| **Web** | GUI (`/web`) · OfficeManager (`/officemanager`) |
| **Help** (IT: *Aiuto*) | Auto-Update · Crash report · Malfunction reports · Check for updates (`/update`) · Help (`F1`) · Shortcuts (`?`) · Documentation (`/docs`) · Report Issues… · About |

The right end of the menu row shows a busy indicator while an operation runs
(`[indexing…]` / `[generating…]` / `[listening…]`, localised), so you can see at a glance
that the agent is working.

## Commands (type `/` for the live list)

| Command | What it does |
|---|---|
| `/help` · `/?` | Full help: commands, shortcuts, API endpoints, online docs |
| `/docs` | Open the online documentation in the browser |
| `/web` | Launch the Giraffe AI web client (auto-installed/updated), auto-connected to this server |
| `/providers` · `/setup` · `/modelsetup` | Open the **LLM & Provider** panel — the active-provider dropdown (the way to change which provider is active) and the provider list with **Add / Edit / Remove** (CRUD applies immediately and persists to `providers.json`) |
| `/email` | Open the **Email (SMTP + IMAP)** panel — outgoing (SMTP) and incoming (IMAP) mail settings, each saved with its own validation |
| `/general` | Open the **General** panel — logging, documents path, auto-start |
| `/model [name]` | Switch the LLM provider for **this chat** (menu when no name given; context-window checked) — the default for new chats is the active provider set in **Settings → LLM & Provider**, it never changes when you use `/model` |
| `/tools [name]` · `/agent` | Choose the agent's tools: quick presets or an individual-tool checklist (Space toggles; see below) |
| `/store` · `/store list` · `/plugins` | List the public tool store: name, version, installed state and description (see [Tool store](#tool-store)) |
| `/store install <name>` | Install a plugin tool from the store into `Tools/<Tool>/` — the host loads it within 30 s, no restart |
| `/taskscheduler [list\|suspend\|reactivate\|remove\|delete\|update\|changeplanning …]` | Deterministic console for the planned work: prints the table of scheduled tasks and changes them without going through the model (see [Scheduled tasks](#scheduled-tasks)) |
| `/toolsetup` | Configure the enabled tools that declare a setup (questions with validation, e.g. the PhoneMission connection) or show their pairing QR code (Team To Do, Operator Panel); each tool is labelled **ok** or **to be configured**, and the host warns at startup when an active tool still needs its setup |
| `/malfunctionreport` | Toggle the agent's malfunction reports and feature requests to the GitHub repository (Help menu toggle; see [Agent reporting](agent-reporting.md)) |
| `/voice [lang]` | Dictate from the server microphone into the input |
| `/tts [text]` | Speak the last agent reply (or the given text) — Kokoro TTS, WAV playback |
| `/ttsengine [name]` | Show the known TTS engines and set the active one (persisted to `appsettings.json`) |
| `/telegram status\|config [set <key> <value>\|reload]\|login-code <code>\|allow\|disallow <user>` | Telegram chat medium: bare `/telegram` opens the interactive panel (status, login code, allow-list, config), the subcommands cover the same actions (see [Telegram](#telegram-chat)) |
| `/features [name] [on\|off]` | Show or toggle session feature flags (voice, tts, ...) |
| `/new` · `/reset` | Start a new session (fresh conversation) |
| `/clear` | Reset the current session history (keeps the session) |
| `/status` | Session state + platform capabilities |
| `/attachments` | File → Add attachments: the full-screen explorer, tick the files to add — keyboard or mouse (a click selects, a second click opens a folder or ticks a file) |
| `/attachments list` · `/attachments rm <id>` | List the attachments, or remove one |
| `/attach [id]` | Toggle a file attachment for the chat (menu when no id) |
| `/shortcuts` · `/keys` | Keyboard shortcuts overlay (also press `?` on an empty input) |
| `/health` | Ping the server, report latency |
| `/retry` | Resend the last prompt (also Ctrl+Y) |
| `/exit` · `/quit` | Save the memory and exit (also Ctrl+C on an empty prompt, or Ctrl+D) |

## Scheduled tasks

The agent plans work with the built-in TaskScheduler tool: one-shot or recurring jobs, saved
as JSON and re-armed after a restart. `/taskscheduler` is the **deterministic** console for
those plans — it never reaches the model, so the answer is always the same. Bare
`/taskscheduler` prints a table with the id, task, next run, recurrence, state and
instruction of every planned task.

| Command | What it does |
|---|---|
| `/taskscheduler` · `/taskscheduler list` · `/tasks` · `/scheduler` | Show the table of scheduled tasks |
| `/taskscheduler suspend <id\|name>` | Pause a task; the definition and the run history are kept |
| `/taskscheduler reactivate <id\|name>` | Resume a paused task (also `reactive`, `resume`, `enable`) |
| `/taskscheduler remove <id\|name>` | Remove the task, keep its run logs |
| `/taskscheduler delete <id\|name>` | Remove the task and its run logs |
| `/taskscheduler update <id\|name> <instruction>` | Replace the instruction the task executes |
| `/taskscheduler changeplanning <id\|name> [time=HH:mm] [days=Mon,Wed] [interval=hours] [repeat=true\|false] [start=yyyy-MM-dd] [end=yyyy-MM-dd] [dayofmonth=N] [dayofyear=N]` | Change the recurrence; only the keys you pass change |

The id is the number in the first column, so a long task name is never needed; a name works
too, in quotes when it contains spaces. Every input that starts with `/` is a command: an
unknown one answers with an "unknown command" note instead of a chat reply.

## Tool store

The generic tools ship with the app; the **niche** ones (LegalAssistantTool and the others
that only some users need) are published in a public catalog and installed on request.
`/store` prints a table — name, version, state (`installed` / `update` / `available` /
`manual`) and description — read from `v1/plugins.json` in
[`Graphene-Lab/AgentBridge-PluginStore`](https://github.com/Graphene-Lab/AgentBridge-PluginStore).

`/store install <name>` downloads the plugin's GitHub Release zip into `Tools/<Tool>/`: the
same payload the release updater applies, so `PluginUpdater` keeps the tool current afterwards.
The host's watcher picks the new folder up within 30 seconds — no restart. An install is
refused while an agent is executing, and a plugin with no release zip (OdooTool) is reported
with the link to its own installer instead.

## Web GUI

`/web` (or the menu **Web → GUI**) opens the agents in your browser. The
[Giraffe AI](https://github.com/Graphene-Lab/GiraffeAI) client — a single static
`index.html` plus its own launcher — is **not part of this repository**: on startup the
server installs it next to the executable (`GiraffeAIWebClient\` folder, from the client's
latest GitHub release). The first install is unconditional; the automatic **update** check
follows the app's auto-update toggle (`--no-update` / **Help → Auto-Update**). Then `/web`
runs the platform launcher (`start.bat` / `start.sh`), which serves the client on
`http://localhost:8000` and opens the browser.

The launch passes `--provider` with this server's endpoint, so the client **registers the
AgentBridge provider (if not already present) and selects it immediately** — no manual
configuration, just start typing.

- The first download needs an internet connection (GitHub); afterwards the client is fully local.
- The client runs in its own launcher window/process and keeps serving after the TUI exits.
- The browser talks straight to this server (`POST /v1/chat/completions`), so CORS is enabled
  and no API key is needed for local use.

## Agent tools

`/tools [name]` (alias `/agent`) switches to a preset — full ids: `default-agent`,
`web-agent`, `search-agent`, `research-agent`, `document-files`, `spreadsheet-files`,
`email-agent`, `office-files`, `multi-files`, `all-files`. Bare `/tools` (or menu
**Settings → Tools**) opens the tool checklist dialog:

- **Core (always on)** — the first line lists the locked core tools (`FileTool`, `GitTool`):
  always active, not toggleable; the only way to change their status is `tools.json`
  (see [MANUAL.md](MANUAL.md) — the picker always reflects the effective state).
- **Active tools** below — every non-core tool actually loaded at runtime (core tools +
  the plugins in `Tools/`), each with a one-line description. **Space** toggles a tool;
  **Close/Esc** saves the marked set as a **custom combination** (sent to the server as
  the additive `tools` field, which overrides the preset's `model`). The enabled core
  tools are always part of the combination.

`all-files` is the dynamic all-in-one agent: every loaded tool the per-tool config leaves
enabled (class-A plugins ON by default; class-B `OfficeTool` OFF unless enabled in
`tools.json`).

The entry-point line at the top of the chat shows the active tools with readable names
(`Tools: File, Web, Git`), so you always know what the agent can do in this conversation.

When you ask for something the current tool set cannot do but another installed tool
can, the agent no longer just says it is unable: it tells you which tool to turn on and
to pick it from the **Tools** menu (`/tools`). It only suggests a tool when the request
clearly matches what that tool does, so a normal question is answered as usual.

## Telegram chat

`/telegram` turns AgentBridge into a **Telegram chat client** (a userbot): people write to
the account in a **private chat**, the message (text and/or file attachments) goes through
the same per-user chat session as the TUI and the HTML client, and the reply — text plus
any files the agent attaches — comes back into the same chat. Text chat only: the Telegram
Client API has no audio-call support, so Telegram is **not** a voice medium (see
[docs/telegram.md](telegram.md)).

**Bare `/telegram`** (or menu **Settings → Telegram**) opens an interactive panel: live
status plus the first-login code field, allow/disallow user, config, reload and
enable/disable — no slash-command syntax to remember. The subcommands below drive the
same actions from the command line:

| Command | What it does |
|---|---|
| `/telegram status` | Live state: enabled, phase (`off`/`conn`/`code`/`2fa`/`on`/`err`), logged-in user, allow-list, agent |
| `/telegram config` | Show the effective configuration (phone, session, allow-list, agent) |
| `/telegram config set <key> <value>` | Change one config key and persist it to `telegram.json` (connection keys restart the bridge) |
| `/telegram config reload` | Re-read `telegram.json` (hand edits made outside the TUI) and apply them |
| `/telegram login-code <code>` | Complete the pending first login (verification code or 2FA password) |
| `/telegram allow <user>` · `/telegram disallow <user>` | Add / remove an allow-list entry (numeric id or `@username`) |

The **status bar** shows a `tg:` segment (`off`/`conn`/`code`/`2fa`/`on`/`err`), refreshed
by the same 3-second poll as SIP. When an agent reply carries attached files, the chat
history shows them as **`[attachment: <path>]`** lines — the files are saved under an
`attachments/` folder next to the executable.

The first login is TUI-guided: `/telegram status` shows `code` while the verification code
is pending, `/telegram login-code <code>` completes it (a 2FA password, if the account has
one, is submitted the same way), and the session persists in `telegram.session` under
`PersistentData\` — no code is asked again. Configuration lives in `telegram.json` under
`PersistentData\` (never touched by updates); edit it by hand, with the setup scripts
(`scripts/setup-telegram.bat` on Windows, `scripts/setup-telegram.sh` on Linux/macOS),
or with these commands. Full
reference: [docs/telegram.md](telegram.md).

## LLM & Provider settings

### The first start asks the question for you

On a fresh installation the app opens a wizard **before** the chat window, because the two
things nobody can guess are the service and its key:

| Field | What it does |
|---|---|
| **Provider** | A list of known services: DeepSeek, OpenAI, Anthropic, Google Gemini, Qwen (DashScope), OpenRouter, Mistral, and the local servers Ollama, LM Studio, or any other OpenAI-compatible endpoint. |
| **Model** | Prefilled when the preset knows a good default; **Fetch models** asks the service itself which models the key can use and offers them in a picker, so the name is never guessed. |
| **API key** | Masked as you type. Local servers need none, and the wizard says so. The line under the field is the page where the key is created. |

**Connect** writes the provider into `providers.json`, marks it as the default and adopts it
for the running process; the chat then starts with it. **Later** is an answer too: the
question is asked once per installation (the marker is `PersistentData/provider-setup.done`)
and the same settings are always available in `/providers`.

`/providers` (aliases `/setup`, `/modelsetup`; menu **Settings → LLM & Provider**) opens the
provider panel:

| Control | What you can edit |
|---|---|
| **Active provider** (dropdown) | The provider that is active now and for new chats. Pick one and press **Save** — that selection becomes the active provider and persists across restarts. |
| **Provider list** | The configured providers; the active one is marked **(attivo)** / **(active)**. **Add / Edit / Remove** manage the list (CRUD applies immediately and persists to `providers.json`). |

- The **active provider** is the one new chats start from. The dropdown is the single way to
  change it: open the panel, choose a provider, press **Save**. The list marker and the
  dropdown agree, and the choice survives closing and reopening the panel and restarting the
  app. There is no separate "set default" button — the dropdown *is* the default.
- **Edit** opens the edit dialog for the provider selected in the list (name, protocol
  OpenAI/Gemini/Anthropic, interaction mode Default/API/CLI, model, base address, endpoint
  path, **API key**, context window, timeout). The API-key field serves every cloud provider
  — any provider whose endpoint is **not** on loopback (`localhost` / `127.0.0.1`) needs one;
  local providers simply leave it empty. The key is shown masked when already set. Editing
  replaces the config in place; removing refuses to delete the last remaining provider. The
  interaction mode is optional: `Default` leaves the decision to the model size — CLI for
  small models, API for large ones; `API`/`CLI` force one of the two. The active mode appears
  on the status page and is reported by `GET /v1/models` as `interaction_mode`.
- `/model` switches **only the current chat** on the fly — it never changes the active
  provider configured here. New chats (Chat → New Chat, `/new`) always start from the active
  provider.
- **Remove** never deletes silently: it first asks for confirmation in a popup
  ("Remove 'X' from the configuration?"). Choosing **Cancel** leaves the provider untouched;
  choosing **Remove** deletes it and persists the change. The provider that is currently
  active is switched back to the default one, and the last remaining provider cannot be
  removed, so the app is never left without a provider.
- The provider list stays in sync with `GET /v1/models`, so an added provider can be switched
  to right away.

## Email settings

`/email` (menu **Settings → Email (SMTP + IMAP)**) opens a single panel with both mail
settings: the outgoing **SMTP** server, port, user, password and recipient, and the incoming
**IMAP** server, port, user and password. Press **Save** to apply; the panel closes only if
validation passes.

## General settings

`/general` (menu **Settings → General**) opens the general panel: step logging on/off
(`logs/` folder), the documents path (re-indexed on change), and auto-start. Press **Save**
to apply; the panel closes only if validation passes. Each settings panel saves independently,
so a bad value in one area never blocks the others.

## Auto-update

Menu **Help → Auto-Update** toggles the automatic update check performed at startup
(checked = enabled, the default). The choice persists to the OS app-data folder
(`<AppData>\agent\autoupdate.json`), so it survives updates. When a newer release is
found, the app downloads it, swaps the files and restarts itself — see
[autoupdate.md](autoupdate.md) for the architecture and `--no-update` for services.

## Keyboard shortcuts

| Shortcut | Action |
|---|---|
| `Enter` | Send the message / run the selected command |
| `/` | Open the slash-command palette (live, filters as you type) |
| `@` | Open the file palette (toggle chat attachments) |
| `?` | Shortcuts overlay (empty input) |
| `Tab` | Complete the selected command in the palette |
| `Esc` | Close dialog · clear input · twice: save memory and exit |
| `Ctrl+C` | Cancel the reply · clear input · on an empty prompt: save memory, then exit |
| `Ctrl+D` | Save the memory and exit (empty input) |
| `Ctrl+L` | Clear the session history (menu bar too) |
| `Ctrl+R` | Reverse-search prompt history |
| `Ctrl+Y` | Retry the last prompt |
| `Up` / `Down` | Prompt history (also Ctrl+P / Ctrl+N) |
| `←` / `→` | Move the cursor (with Ctrl: by word) |
| `Ctrl+A` / `Ctrl+E` | Select all / jump to end of the input |
| `Ctrl+U` / `Ctrl+K` | Delete to start / to end of the line |
| `Ctrl+W` | Delete the word before the cursor (also Ctrl+Backspace) |
| `PgUp` / `PgDn` | Scroll the conversation history |
| `F1` | Full help page |
| `F10` | Activate the menu bar |
| `F12` | Hide the window (restore it from the tray icon, the Dock or the taskbar) |

The conversation auto-follows the stream while you are at the bottom; scrolling up
(wheel or `PgUp`) pauses the follow so you can read, and scrolling down or sending a
message resumes it.

### Exiting: the memory is saved first

Memory is written when a session is **closed** (`.mem/memory.json`, `.mem/skills.json`).
Quitting used to stop the UI loop only, so the conversation you had interactively was
thrown away without anything remembered. The exit is therefore a two-step gesture:

1. `Ctrl+C` on an empty prompt (or `Esc` twice, `Ctrl+D`, `/exit`) clears the window and
   starts the **memory save** — every open session is closed, which is what writes the
   memory. A spinner and a "saving memory…" message show the operation in progress, and
   every key is ignored until it finishes.
2. When the save is done the message becomes *memory saved · Ctrl+C to exit*: press
   `Ctrl+C` now to quit. **Typing a prompt instead** simply continues in a fresh session,
   so nothing is lost by pressing the key too early.

A session still busy after the save budget is left open (and logged) rather than disposed
under a running agent; the status line reports how many sessions were closed.

## Hiding the window (`F12`)

`F12` sends the UI out of the way and back, without closing anything — the chats keep
their state while the window is hidden.

| Platform | What happens | How to bring it back |
|---|---|---|
| Windows | The console window is hidden and a notification-area icon appears | Click the tray icon, or press `Ctrl+Alt+F12` (then `Ctrl+Shift+F12`, then `Alt+F12` if another app owns that chord) |
| macOS | Terminal / iTerm2 is hidden (`osascript`, System Events) | Click the Dock icon |
| Linux (X11) | The window is hidden with `wmctrl` (fallback `xdotool`) | Click the taskbar entry |

Where the platform cannot hide a window (no tray support, no `wmctrl`/`xdotool`, a remote
session), `F12` changes nothing and the status line says the feature is not supported
here, so the key is never a dead end. On Windows the hide only happens when the tray icon
was actually registered — otherwise the window is left alone instead of disappearing with
no way back. `F12` hidden mode is also undone automatically when the app exits.

## Mouse

Terminal.Gui provides native cross-platform mouse support: menus and dialogs are
rendered inside the layout and **Esc always cancels them** cleanly (`/model`,
`/tools`, `/attach`).

| Action | Effect |
|---|---|
| Mouse wheel (conversation) | Scroll the history |
| Mouse wheel (dialog/list) | Move the selection |
| Click the input line | Position the text cursor |
| Click a dialog/list row | Select it |
| Double-click a list row | Run it |

The terminal switches to the alternate screen buffer and restores it on exit.

## Localisation

The TUI is fully localised for **EN, IT, FR, ES, DE, RU** using the standard .NET
resource-file approach (`Resources/Dictionary.resx` + per-language satellites). The app
runs in the **system language when supported, otherwise English** — the correct file is
selected automatically via `CultureInfo.CurrentUICulture` (a French system picks `fr`, a
German one `de`, any other culture falls back to the neutral English resource).

| File | Language |
|---|---|
| `Resources/Dictionary.resx` | English (neutral default) |
| `Resources/Dictionary.it.resx` | Italian |
| `Resources/Dictionary.fr.resx` | French |
| `Resources/Dictionary.es.resx` | Spanish |
| `Resources/Dictionary.de.resx` | German |
| `Resources/Dictionary.ru.resx` | Russian |

Rules and conventions:

- **Command names are never translated** — `/help`, `/model`, `/tools`, `/voice`, `/tts`,
  `/files`, … keep their English names in every language (they are also the API contract).
  Only the command *descriptions* shown in the palette/help are localised.
- All UI strings (menus, help pages, dialogs, status notes, picker hints) come from
  `Dictionary.*` (the strongly typed Designer generated from the resx). New UI strings go
  into the resx files, never hardcoded in `Tui.cs`.
- **System-generated agent results are localised too.** AIOrchestrator no longer returns
  hardcoded English messages ("Max iterations reached", "LLM returned no response", the
  "Done" fallback): it returns a locale-neutral `AgentResultCode` enum (plus a machine
  `FailureReason` for a failed provider call) and AgentBridge maps each code to the phrase in
  the dictionary for the current language (see `AgentResult.cs` and the shared
  `AgentResultDisplay.cs`, used by every chat surface — the HTTP/MCP endpoints and the
  OfficeManager employee bubbles alike). The agent's own LLM text passes through
  untouched, since the model is instructed to reply in the language of the request.
- Voice/TTS languages (`/voice`, `/tts`) keep following `SystemLang` (machine `CurrentUICulture`
  via `SystemLang.Get()`), independently of the UI dictionary.

To add a new language: copy `Resources/Dictionary.resx` to `Dictionary.XX.resx`
(XX = ISO 639-1 code), translate the values, and rebuild — the SDK picks the new satellite
up automatically.

### Forcing a language for one run

`--lang <code>` (or the `AGENTBRIDGE_LANG` environment variable) starts the app in that
language regardless of the operating system:

```bash
agent --tui --lang en
set AGENTBRIDGE_LANG=de && agent --tui
```

It is meant for guides, screenshots and support calls — an Italian machine can show the
English UI without changing Windows. The switch only sets `CurrentUICulture`; nothing else in
the app hardcodes a language.

## Launch modes

How the app starts — terminal UI, server only, or forced UI — is covered in
[docs-dev/ARCHITECTURE.md](../docs-dev/ARCHITECTURE.md#launch-modes).

---

See also: [README](../README.md) · [API reference](API.md) · [Architecture](../docs-dev/ARCHITECTURE.md) · [Developer guide](../docs-dev/TUI-DEVELOPMENT.md) (Terminal.Gui v2, for TUI code changes — developers, not shipped)
