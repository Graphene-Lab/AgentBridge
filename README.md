# AgentBridge (codename "AGENT") — AI personal assistant that promises to replace humans in office work

Add agentic power to your work! An **AI personal assistant** that automates tasks and your work without sacrificing privacy.
We're happy to put this powerful tool in your hands to automate your business while reducing staff costs, providing you with the most advanced AI technology in the office automation industry.

AgentBridge is a self-hosted server that runs its own AI agents behind two primary interfaces in a single process: a full-screen chat terminal (TUI) and an HTTP API that speaks the standard OpenAI protocol, so any OpenAI-compatible client drives the same agents.

Chat in the terminal while scripts, bots, and apps use the same agents on the same port:
same process, same conversations, no bridges, no synchronization.

To be explicit about what the compatibility is and is not: AgentBridge is OpenAI-standard on the outside, not on the inside. It *is* a standard OpenAI server to any OpenAI client — SDKs, bots and scripts talk plain `POST /v1/chat/completions` and reach the same agents. It does **not** run on a standard agent system: the agent core is our own engine (AIOrchestrator/AgentHarness), and its defining concept is that an agent's abilities are **compiled .NET assemblies** loaded as plugins from the `Tools/` folder and driven in-process — no interpreters, no remote tool servers, no standard agent glue between the agent and its actions. That is the Universal Tool System described below, and it is the architectural difference that sets this product apart.

It is the first **agentic** **harness** system for next-generation artificial intelligence that introduces significant innovations, raising the bar for all competitors in the industry. The system encapsulates agentic functions in a well-designed sandbox that prevents companies from suffering damage from an AI that is not properly controlled, while at the same time allowing them to entrust real business tasks to the AI, with a very high level of privacy and confidentiality.

AgentBridge stands apart from the harnesses you are familiar with because it is designed to let even people with no technical skills — your grandma, for example — use it without risking damage: file actions are reversible thanks to versioning, the agent is confined to a space bounded by guardrails built in by design, and no code-agent features are provided, precisely to prevent code from being created or executed. It can also be supplied together with our cloud platform, which synchronizes the file area in real time with a private, encrypted cloud located within your own company. In short, it is a product any employer can make available to their employees to support office work and make business processes more efficient. With traditional harnesses, a badly worded prompt could destroy documents, wipe the work drive, or cause other kinds of damage; our focus, by contrast, has been on creating a safe tool for office use.

![Replace humans in offices](media/agent-bridge-poster.png)

> **Why teams choose this architecture**
> AgentBridge is built on the AIOrchestrator library model: one runtime, one agent core, and one consistent operational flow across terminal and API. The result is faster execution, lower integration overhead, and stronger control than traditional multi-server MCP setups. Read the white paper: [Why the AIOrchestrator Library Model Outperforms Traditional MCP Deployments](docs/AIORCHESTRATOR-WHITEPAPER.md).

## More than one application: an ecosystem that runs the business

AgentBridge is **not a single application**. It is the engine at the centre of an **ecosystem of
applications of the same family** — each one a face of the same agent — and the host that assembles it.
The host does the work that has always been office work: documents, spreadsheets, presentations, email,
ERP, business intelligence, legal research, the web, the telephone, the scheduler. The companion
applications add what a single-machine assistant does not have on its own: a shared plan for a team of
people and agents, a telephone line that turns conversations into work, and a station app that carries
the work to the shop floor.

| Piece | What it is | What it adds |
| :--- | :--- | :--- |
| **AgentBridge** (this repository) | The host: terminal UI, web GUI, OpenAI-compatible API, MCP, Telegram, SIP, OfficeManager | The agent and its abilities: documents, email, web, ERP (AI ERP and Odoo), Power BI, legal, scheduling, deterministic memory, structural sandbox |
| **[Team To Do](https://github.com/Graphene-Lab/team-to-do)** | A trustless collaborative task manager for Windows, Android and iOS | The team workspace: teams and roles, projects, approval and rework workflow, comments, chat with the agent, reports, employee mode with PIN, Thank You points |
| **PhoneMission** *(separate repository)* | A bridge that owns a phone line | The voice agent on the telephone: incoming and outgoing calls, a shared contact card per person, transcripts handed to the agent as tasks |
| **[Operator Panel](https://github.com/Graphene-Lab/Operator-Panel)** | The app at the work station (browser, Windows/Linux desktop, Android tablet) | The production job on the shop floor: quantities done and scrapped, completion, OPC UA telemetry, panels built and versioned by a coding harness |
| **[AI ERP](https://github.com/Graphene-Lab/AI-ERP)** · **Odoo Community** (via [OdooTool](https://github.com/Graphene-Lab/OdooTool)) | Two ERPs the agent drives | The company's core systems: sales and purchase cycles, stock, invoices, payments, projects, reports |

The pieces are independent repositories published on GitHub by Graphene-Lab, and they join by
**pairing, not by an account**: a QR code shown in the AgentBridge terminal (`/toolsetup`) pairs Team
To Do and Operator Panel to the plugins running inside the host, a beacon on the local network lets a
station find the host by itself, and the contacts, the tasks and the documents are files on the machine
that owns the agent. The only network piece in the loop is a blind router that forwards encrypted
packets it cannot read.

Read on for the two sides this ecosystem covers — **[Business management](#business-management-the-agent-runs-the-companys-operations)**
and **[Team collaboration](#team-collaboration-people-and-agents-in-the-same-workspace)** — and for
the **[loop they form together](#the-ecosystem-at-work-an-ai-run-mes-from-a-phone-call-to-the-shop-floor)**.

## The architecture: one solution, and everything in it is a plugin

AgentBridge is **not a single project**. It is a **solution** — a set of .NET projects that form
one whole — and the repository you are reading is only the *host* that assembles it. The other
pieces live in repositories of their own, and each one is a plugin: a library that gives the agent
one family of abilities.

| Layer | What it does | Where it lives |
| :--- | :--- | :--- |
| **AgentBridge** — the host | Terminal UI, OpenAI-compatible API, sessions, voice, TTS, Telegram and SIP bridges, OfficeManager | **this repository** |
| **AIOrchestrator / AgentHarness** — the core | The agent loop, the deterministic memory, and the tool contract every plugin implements | [Graphene-Lab/AIOffice](https://github.com/Graphene-Lab/AIOffice) |
| **The plugins** — the abilities | One compiled library per domain: Word, Excel, PowerPoint, PDF, podcasts, CAD, maps, ERP, Odoo, Power BI, Markdown | one repository each — list below |
| **The support libraries** | Deterministic code intelligence that reads a compiled assembly and derives its tool interface from it | [UISupportGeneric](https://github.com/Graphene-Lab/UISupportGeneric) · [GiraffeAI](https://github.com/Graphene-Lab/GiraffeAI) |

```mermaid
flowchart TB
    subgraph Host["AgentBridge — the host (this repository)"]
        TUI["Terminal UI · Web GUI · API"]
        LOOP["Agent loop<br/>(AgentHarness)"]
    end
    subgraph Plugins["Tools/ — the plugins folder"]
        DOC["OfficeTool → .docx .xlsx .pptx .pdf"]
        WORD["DocumentTool → Word"]
        SHEET["SpreadsheetTool → Excel"]
        DECK["PresentationTool → PowerPoint"]
        MORE["PodcastTool · MapTool · FreeCADTool<br/>ErpTool · OdooTool · PowerBITool …"]
    end
    TUI --> LOOP
    LOOP -- "direct method call<br/>in-process, no protocol" --> DOC
    LOOP --> WORD
    LOOP --> SHEET
    LOOP --> DECK
    LOOP --> MORE
```

**No project references a plugin at compile time.** The host hands the agent tool *names*; the
plugin host scans the plugins folder (`Tools/`, next to the executable) at startup, loads the
assemblies and resolves those names to real types at runtime — then hot-adds any plugin that
appears later, 30 seconds after it lands. Adding an ability means dropping a folder in: no
rebuild, no registration, no service to start, no schema to keep in sync.

### The idea: the agent calls software, not a protocol

The mainstream way to make an agent agentic is MCP: the model speaks JSON-RPC to a separate
process, which does the work and answers. AgentBridge does the opposite, and that is why this
product is a solution of libraries instead of a bundle of servers.

**The agent uses the library directly.** It has to create or modify a Word document? It calls the
library that edits Word documents — exactly the way any application calls a low-level library —
and gets the result back as a value, in the same process, as a native method call.

Concretely, what changes:

- **No protocol hop.** No second process, no HTTP round-trip, no serialization between the agent
  and its action: a tool call *is* a method call. The failure modes of a protocol — timeouts,
  transport errors, version skew between client and server — simply do not exist.
- **Granular control, not a reduced surface.** The agent drives the real API of the library, not
  the handful of endpoints someone decided to expose: it can style a run of text, set a page
  break, keep a template's numbering — every parameter the library accepts.
- **Deterministic interfaces.** The tool interface is derived from the compiled code, so the model
  is offered the methods that exist and only those: no invented endpoints, no drifting schema.
- **Type-safe errors.** A failure arrives as a .NET exception that the harness catches and reports
  back in words the model can act on — not as an opaque protocol error.
- **Context economy.** Only the plugins that are **enabled** exist for the agent. A disabled
  plugin is absent from the catalog entirely: it costs zero context tokens and cannot be
  hallucinated, because for the agent it does not exist. Abilities are not paid for twice — once
  in the prompt prefix on every turn, and again when they are unused. The agent cannot switch one
  on either: nothing in the tool set writes the tool policy, so what an agent is allowed to do
  stays your decision — taken from `/tools`, from `tools.json`, or from the `tools` field of an
  API request.
- **One artifact, no drift.** The tool and the code it calls are the same assembly, built and
  shipped together.
- **A sandbox around every call.** Every tool call passes through the harness, which enforces the
  action perimeter structurally — no plugin method can step outside it.

MCP solved a real problem: reaching software you cannot link against, written by someone else,
running somewhere else. As the *general* architecture of a system you build yourself, though, it
puts a protocol where a function call belongs, and pays for that in latency, in configuration and
in context window. Here the software is ours, it is compiled, and it sits on disk — so the agent
gets the libraries themselves, and the architecture the agent follows is the one programmers
already use.

MCP stays in the product as an **interoperability** channel, not as an internal one: outside
clients can drive these agents over MCP ([Use AgentBridge as an MCP server](#use-agentbridge-as-an-mcp-server)),
and the agent can reach third-party MCP servers it is given. What it never does is speak MCP to
its own abilities — those are assemblies, called directly.

**The plugins** — each a repository of its own, each a compiled library:

- **Documents** — [OfficeTool](https://github.com/Graphene-Lab/OfficeTool) (real DOCX/XLSX/PPTX/PDF
  from a prompt), [DocumentTool](https://github.com/Graphene-Lab/DocumentTool) (Word: paragraphs,
  tables, headers, charts, images), [SpreadsheetTool](https://github.com/Graphene-Lab/SpreadsheetTool)
  (Excel: cells, ranges, styles, charts, tables),
  [PresentationTool](https://github.com/Graphene-Lab/PresentationTool) (slide decks PPTX and HTML),
  [OfficeSupportTool](https://github.com/Graphene-Lab/OfficeSupportTool) (document workflows from
  HTML content)
- **Media and research** — [PodcastTool](https://github.com/Graphene-Lab/PodcastTool) (script, TTS,
  mixing, RSS), [MapTool](https://github.com/Graphene-Lab/MapTool),
  [AllToMarkdown](https://github.com/Graphene-Lab/AllToMarkdown) (any document format → Markdown)
- **Engineering and business** — [FreeCADTool](https://github.com/Graphene-Lab/FreeCADTool)
  (parametric 3D CAD), [ErpTool](https://github.com/Graphene-Lab/ErpTool),
  [OdooTool](https://github.com/Graphene-Lab/OdooTool),
  [PowerBITool](https://github.com/Graphene-Lab/PowerBITool)
- **Coordination and production** — [PhoneMissionTool](https://github.com/Graphene-Lab/PhoneMissionTool)
  (telephone missions, finished calls triaged into tasks, the agent's Team To Do side) and
  [OperatorPanelTool](https://github.com/Graphene-Lab/OperatorPanelTool) (production jobs, stations,
  OPC UA telemetry, panel harness commands)
- **Always in the front line** — WebTool, FileTool, GitTool, TaskSchedulerTool and
  MalfunctionReporterTool ship inside the host, because every agent needs them on its first turn.

Writing one yourself is the whole integration: derive from `BaseAgentTool`, build, drop the folder
into `Tools/`, and the agent can use it. How the pieces fit together — the system tools inside the
engine, the plugins loaded from `Tools/`, and how a name becomes a type — is described in
[AgentBridge → AIOrchestrator → tools](docs-dev/02-AgentBridge-AIOrchestrator-Tools.md).

## Install & download

[![Download for your OS](https://img.shields.io/badge/Download%20for%20your%20OS-238636?style=for-the-badge&logo=download&logoColor=white)](https://graphenelab.it/AgentBridge/download/)
[![Latest release](https://img.shields.io/github/v/release/Graphene-Lab/AgentBridge?style=for-the-badge&color=1f6feb)](https://github.com/Graphene-Lab/AgentBridge/releases/latest)
[![MCP server](https://img.shields.io/badge/MCP%20server-modelcontextprotocol.io-6f42c1?style=for-the-badge)](https://registry.modelcontextprotocol.io/v0.1/servers?search=io.github.Graphene-Lab%2Fagentbridge)

The **Download for your OS** button detects your platform and starts the right archive
(~460 MB, self-contained — no .NET installation needed, Kokoro TTS voices included).
Prefer the terminal? One line is enough:

| Platform | One-line install |
|---|---|
| **Windows** (PowerShell) | `irm https://graphenelab.it/AgentBridge/install.ps1 \| iex` |
| **Linux / macOS** | `curl -fsSL https://graphenelab.it/AgentBridge/install.sh \| bash` |

The one-liners download the latest release for your platform into `~/.agentbridge`
(`%LOCALAPPDATA%\AgentBridge` on Windows) and print how to start it. Direct links:

[![Windows 64-bit](https://img.shields.io/badge/Windows%2064--bit-0078D6?style=flat-square&logo=windows&logoColor=white)](https://github.com/Graphene-Lab/AgentBridge/releases/latest/download/agentbridge-win-x64.tar.gz)
[![Linux x64](https://img.shields.io/badge/Linux%20x64-FCC624?style=flat-square&logo=linux&logoColor=black)](https://github.com/Graphene-Lab/AgentBridge/releases/latest/download/agentbridge-linux-x64.tar.gz)
[![Linux ARM64](https://img.shields.io/badge/Linux%20ARM64-FCC624?style=flat-square&logo=linux&logoColor=black)](https://github.com/Graphene-Lab/AgentBridge/releases/latest/download/agentbridge-linux-arm64.tar.gz)
[![macOS Intel](https://img.shields.io/badge/macOS%20Intel-000000?style=flat-square&logo=apple&logoColor=white)](https://github.com/Graphene-Lab/AgentBridge/releases/latest/download/agentbridge-osx-x64.tar.gz)
[![macOS Apple Silicon](https://img.shields.io/badge/macOS%20Apple%20Silicon-000000?style=flat-square&logo=apple&logoColor=white)](https://github.com/Graphene-Lab/AgentBridge/releases/latest/download/agentbridge-osx-arm64.tar.gz)

### Linux also as a desktop app (Flatpak)

AgentBridge is published for Linux as a **Flatpak desktop application** — the engine plus
the bundled Giraffe AI web client in its own window (WebKitGTK), with an application
icon in the launcher. Builds are **automatic at every release** (x86_64 & aarch64):

[![Linux Flatpak x86_64](https://img.shields.io/badge/Flatpak%20x86__64-1f6feb?style=flat-square&logo=flatpak&logoColor=white)](https://github.com/Graphene-Lab/AgentBridge-Linux/releases/latest/download/agentbridge-linux-x86_64.flatpak)
[![Linux Flatpak aarch64](https://img.shields.io/badge/Flatpak%20ARM64-1f6feb?style=flat-square&logo=flatpak&logoColor=white)](https://github.com/Graphene-Lab/AgentBridge-Linux/releases/latest/download/agentbridge-linux-aarch64.flatpak)

```bash
# one time: add the Flathub remote (shared runtime)
flatpak remote-add --user --if-not-exists flathub https://dl.flathub.org/repo/flathub.flatpakrepo
# install the latest desktop bundle (x86_64; use the -aarch64 asset on ARM64)
flatpak install --user -y \
  https://github.com/Graphene-Lab/AgentBridge-Linux/releases/latest/download/agentbridge-linux-x86_64.flatpak
```

Launcher entries: **AgentBridge** (desktop chat window, engine auto-started headless) and
**AgentBridge (Terminal)** (classic TUI). Releases are published automatically in
[Graphene-Lab/AgentBridge-Linux](https://github.com/Graphene-Lab/AgentBridge-Linux)
(dual-arch bundles for x86_64 & ARM64). A listing on the Flathub store is under
evaluation.

Built on the [AIOffice](https://github.com/Graphene-Lab/AIOffice) agent orchestrator
(`AIOrchestrator`), AgentBridge brings the agents to **everything**:

- **You, in the terminal** — a modern chat UI (Terminal.Gui) with streaming replies, a `/`
  command palette, file attachments, voice dictation and in-process neural text-to-speech.
- **Any OpenAI-compatible client** — SDKs, bots and scripts talk plain
  `POST /v1/chat/completions` to the same agents. No plugin, no custom SDK, no lock-in.

**OfficeManager — watch your AI team work (and give the lazy ones a nudge)**

Every agent becomes a little person in a 16-bit office, so you can actually **see what your
AI team is doing** instead of reading logs: they walk in through the door, sit at a desk and
get to work — the tool they are using appears in a speech bubble over their head (a web
search, a file lookup, a document…). Talk to an agent from the chat to give it a new task or
ask how it is going, and when it finishes it gets up and leaves through the door. A roaming
employee with "nothing to do" is always available: give it a task and it becomes a brand-new
agent on the spot. Great for keeping an eye on many agents at once — and for spotting anyone
who seems to be working very hard… at pretending. 😉

![OfficeManager — the agents' office](media/office-manager-demo.gif)

## Demo gallery

A visual showcase — new demos are added here as they are produced.

**Terminal UI** — streaming agent replies, the `/` command palette with live filtering, and
the status bar that follows the server, model, session and context window:

![AgentBridge terminal UI demo](media/demo.gif)

**PowerPoint-style presentations generated by the agent** — describe the deck you need and
the agent designs the slides for you:

![AgentBridge presentation demo 1](media/demo1.gif)

![AgentBridge presentation demo 2](media/demo2.gif)

**Detailed PDF market & financial analysis reports generated by the agent** — request a market analysis, financial analysis, or report of any kind and the agent will use proprietary "AI Exoskeleton" augmented artificial intelligence algorithms to generate accurate PDF documents with authoritative sources such as Deloitte, KPMG, E&Y, etc.:

![Market & financial analysis](media/enanced_doc_demo.gif)

**Real office documents generated from a plain prompt** — ask for an invoice or an employment contract, attach the data, and the agent produces the finished document from the official templates, ready to use in the office. These two were generated end-to-end by the agent (material check → DOCX) in a real use case:

![Invoice generated by the agent on request](media/invoice.png)

This is an employment contract in Word format, completely generated by the agent with a simple request. The AI agent has no limitations; it can create any type of document, remember the style and maintain it for future use, or modify it if necessary to customize it or add new elements.

![Employment contract generated by the agent on request](media/contract.png)

An Excel spreadsheet (data table + chart, single A4 page) created by the agent on request from a plain prompt — the user asks for a workbook in English, the agent builds it with the SpreadsheetTool (data, styles, chart, A4 page setup) and delivers the finished file:

![Excel spreadsheet generated by the agent on request](media/spreadsheet-demo.png)

**WebTool — the agent's hands on the web** — WebTool is the instrument that lets an agent
carry out complex tasks directly in a real, visible browser: navigate, sign in, fill forms,
click, publish, research. Publishing to a social network is just **one** of the possible use
cases. The animation below shows a real example executed end to end: the agent opens
LinkedIn, signs in with its saved credentials and publishes a post announcing that
AgentBridge is now fully open-source under AGPL v3.0 — every step verified deterministically
(composer open → text read back → post confirmed on the profile).

![Agent publishing a real LinkedIn post via WebTool](media/linkedin-post-demo.gif)

**Podcast episodes generated by the agent** — ask for a podcast on any topic and the agent does
the whole production: research (recent international news for news/event topics, general
material for evergreen ones), a three-act narrative, the ~30-minute script, the narration
recorded with the in-process Kokoro TTS, and the assembly — welcome intro, jingle, body on a
soft ducked background bed, host farewell and a closing stinger — into a ready-to-publish
**MP3 plus its RSS feed** (iTunes-compatible) under `/podcast/`. Sample episode (English,
generated end-to-end by the agent):

[![Podcast sample episode — click to play (MP4, English, ~42 s)](https://raw.githubusercontent.com/Graphene-Lab/AgentBridge/master/media/podcast-player.png)](https://raw.githubusercontent.com/Graphene-Lab/AgentBridge/master/media/podcast-example.mp4)

**Parametric 3D CAD — the agent designs real mechanical parts in FreeCAD** — with the
[FreeCADTool](https://github.com/Graphene-Lab/FreeCADTool) plugin the agent drives a live
[FreeCAD](https://www.freecad.org) instance to build parametric 3D models: primitives,
PartDesign bodies with sketches, pad / pocket / revolve / groove, linear / polar / mirror
patterns, fillet / chamfer, boolean fuse / cut / common, real involute and helical gears
(FCGear), and import / export of the standard CAD formats (STEP, STL, 3MF, OBJ, IGES). The
animation shows a turbine impeller — a 12-blade rotor with a revolved hub, top cap, mounting
flange, outer shroud, central bore and a bolt circle — built as a single solid and rendered by
orbiting the FreeCAD camera. The tool sets itself up: it auto-starts a headless FreeCAD and
auto-installs the gear add-on in the background, telling you what is happening with a desktop
notification in your own language.

![Parametric CAD — a turbine impeller built by the agent in FreeCAD](media/freecad-demo.gif)

## Agent Bridge: Your AI Assistant for Office Work

Agent Bridge is a tool that allows you to connect to your preferred AI, transforming it into your personal assistant: a tireless worker capable of handling office tasks such as drafting complex documents, working with spreadsheets, interacting with email, and performing internet-based activities—all while having full awareness of your company's knowledge base: clients, documents, products, and everything stored in your archive.

Agent Bridge positions itself as an enterprise-grade AI automation platform for businesses or private individuals seeking AI solutions. It runs on your own hardware — a laptop, a mini PC, or a dedicated AI box — and the knowledge base it reads is a plain folder on disk, not a cloud upload: everything you already store there becomes part of the AI's understanding, enabling it to work as a tireless employee and carry out office work. The product fits within the enterprise segment, capable of indexing and managing even several terabytes of data — while your files never leave your machine — and can generate PDF documents with a level of detail and precision that is unmatched.

Our **Agentic AI** is designed to be installed on standalone devices, such as mini PCs and dedicated AI hardware, effectively transforming them into truly autonomous agents. An agentic system, in fact, is not simply meant to execute a task on command but is built to pursue a complex objective with full autonomy, and its key characteristics go well beyond running a single instruction. First and foremost, it possesses planning and reasoning capabilities: when faced with a request like "organize a trip to Tokyo," the system does not merely react but breaks the goal down into a series of logical sub-goals, such as booking a flight, selecting a hotel, and creating a coherent itinerary. This planning phase is then put into action through the active use of external tools: the agent is capable of calling APIs, executing code, searching the internet, and interacting with databases or other applications to independently gather information and take action. To manage this level of complexity, the system maintains a structured memory, both short-term and long-term, of the actions taken and the information collected, allowing it to adapt its plan along the way. Its operation is based on a continuous loop of execution and feedback: it performs an action, observes the result – for instance, an error during a flight search – evaluates whether this result is bringing it closer to the final goal, and accordingly adjusts its next step. This cycle of action, observation, and adaptation continues until the objective is fully achieved. Our hardware support strategy targets a range of devices, starting with high-performance processors like the **Xiaomi AI Cube**, the **16-core AMD Ryzen AI Max+ 395**, the **12-core AMD Ryzen AI 9 HX 370**, the **NVIDIA GB10 Grace Blackwell Superchip**, the **14-core Arm-based NVIDIA Jetson T5000**, and the **20-core NVIDIA RTX Spark**. For the entry-level segment, we maintain compatibility with ARM-based technology, specifically supporting the **Rockchip RK3588**, **Rockchip RK3576**, **Qualcomm Snapdragon 865**, **Qualcomm Snapdragon X2 Elite**, **MediaTek Genio 420**, and **MediaTek Genio 360** chipsets.

## Innovative Features

- **Proprietary Deterministic Memory — the Agent Never Forgets**
  A proprietary deterministic memory keeps the agent permanently aware of the things, facts,
  people and documents it has already handled: every conversation leaves a trace, and every new
  request instantly brings back the precise relevant context. No other system on the market does
  this: conventional agents try to "remember" by re-elaborating context through the model itself,
  while our memory retrieves deterministically — zero reasoning iterations wasted on recollection,
  a faster workflow, and an agent that is always lucid and grounded in everything it has already
  worked on. This original, proprietary algorithm is exclusive to AgentBridge and places it at
  the top of the agentic sector with highly innovative technology.
  Five complementary mechanisms make it up — deterministic NameOrKey memory, the
  document archive with its streaming index, skills memory, scheduler memory, and the
  chat history in the context window. The streaming index is hardware-optimized: its
  vector is built from 8-byte (64-bit) elements — the native block size of x64 and
  arm64 chips — read as a single linear stream, with no semantic trees or graph
  correlations to juggle. Context is selected deterministically from the prompt and
  handed to the model ready-made, at zero token cost and with no LLM call spent on
  recollection. This is what lets AgentBridge surface context from **terabytes of
  data on an ordinary home computer, with no GPU and no dedicated indexing model** —
  and, offered trustlessly so your data never leaves your machine, makes it a genuine
  **privacy-first** system with no real analog in the enterprise space.
  How this holds up under measurement — including a reproducible enterprise-scale
  retrieval benchmark and an architecture-faithful LongMemEval-S run, with an honest
  comparison against published systems — is documented in
  [Memory Benchmark](docs/MEMORY-BENCHMARK.md); the runnable harnesses are in
  [`benchmark/`](benchmark/README.md).

- **AI Assistant Available 24/7 via SIP Protocol**
  The system provides a fully integrated AI agent that can be reached at any time through SIP‑based telephone access. It operates as a dedicated personal assistant capable of natural voice interaction, immediate task execution, and uninterrupted availability. Unlike a human secretary who may be distracted or unavailable, this assistant remains consistently focused, reliable, and committed to carrying out assigned duties with precision.

- **Full Telegram Integration — Your Agents on Your Messenger**
  AgentBridge connects to Telegram as a user account (WTelegramClient, MTProto) and behaves like any other chat client: send a private message — text or files — and the agents reply in the same chat, including the documents they produce. Attachments are supported both ways, first login is guided from the TUI (verification code), an optional allow-list restricts who can talk to the agent, and the configuration lives in `telegram.json` (editable from the TUI, by hand, or with the guided setup scripts). See [docs/telegram.md](docs/telegram.md).

  ![Telegram agent chat](media/telegram-agent.png)

- **AI‑Exoskeleton Technology for Enhanced Model Performance**
  Our proprietary AI‑Exoskeleton framework significantly amplifies the capabilities of AI models while reducing bias in complex document processing. Just as an exoskeleton enables a human to lift weights far beyond natural limits, AI‑Exoskeleton empowers smaller models to outperform frontier‑scale systems in specific office workflows. It strengthens analytical consistency, improves the accuracy of business reports and technical documentation, and produces ready‑to‑use PDF outputs with exceptional reliability. This technology transforms artificial intelligence into a genuinely augmented professional tool capable of sustaining cognitive workloads that would normally require specialized human teams.

- **True Application‑Level Sandbox — Agents Cannot Act Outside Their Tools**
  Every agent operates inside a virtual workspace path that acts as a real sandbox: a limited action perimeter that no tool method can breach. The agent's only way to touch the world is through its tool methods — no shell, no OS API, no direct network, no filesystem access beyond what a tool explicitly exposes — so the perimeter is enforced structurally by code, not by prompt instructions that a crafted input could bypass. Competing systems either trust the prompt alone (defeatable by injection) or require expensive OS‑level sandboxes (chroot, Docker, VMs) that a common user cannot set up. Here the sandbox is application‑level and zero‑infrastructure, yet absolute: powerful inside its perimeter, harmless outside it.

- **GDPR‑Ready Anonymization — Privacy by Design for External Providers**
  A robust anonymization service protects personal data — names, keys and sensitive identifiers — before any request reaches an external LLM provider (Copilot, Gemini, ChatGPT, DeepSeek and more), and restores it seamlessly in the reply. It is enabled with a single switch, adds no perceptible latency to agentic interactions, and is completely transparent to the user: the agent keeps its full power while the machine never exposes what should stay private. This makes the platform a strong fit for the European market, where GDPR compliance is a hard requirement.

- **Universal Tool System (UTS) — Tools That Run Natively, Not as Scripts**
  with **hot‑add**: new plugins are activated live, 30 seconds after they appear, without a restart. End‑user guide: [Tools — the agent's hands](docs/guide/00-How-It-Works.md#tools--the-agents-hands).

- **Native MCP Interoperability — One Agent, Standard Control**
  AgentBridge now exposes its autonomous runtime through a native MCP interface, so the same production agent can be controlled from standard MCP clients without external adapter layers. This means one orchestrator, one memory flow and one operational perimeter across terminal chat, OpenAI-compatible integrations and MCP ecosystems. In practice, teams can adopt AgentBridge as a high-capability agent core while preserving protocol-level compatibility and reducing integration complexity.

- **Autonomous Task Scheduling — Your Agent Keeps Working on Its Own**
  AgentBridge doesn't just act on command: it can plan work ahead and continue on its own, according to the real needs of your business. Tell it what matters, and it remembers deadlines, decides when it is time to act, and handles recurring duties on a preset cadence — day after day, without anyone having to ask twice. Reports, checks, follow-ups and scheduled activities all proceed on time, even while you are away: the agent schedules the work, carries it out automatically and records the outcome. A true always-on colleague, not a tool that waits for instructions.

- **ERP Integration — The Agent Runs the Company's Core Business**
  AgentBridge connects to [AI ERP](https://github.com/Graphene-Lab/AI-ERP), a free open-source ERP, through the [ErpTool](https://github.com/Graphene-Lab/ErpTool) plugin. Once it is installed and turned on, the agent can run the real daily operations of a company end to end: create a quote, turn it into an order, deliver it, issue the invoice and record the payment; or the whole purchase cycle — raise a request, make the purchase order, receive the goods, match the supplier bill to the order and the receipt, and pay it; plus stock transfers, reservations, cycle counts, and reports such as sales by customer and the receivables aging. The agent works as a normal ERP user through a JWT-secured API, so every company rule and permission still applies — it never writes to the database directly. Paired with the scheduling feature above, routine business runs by itself: *"every morning, invoice what was delivered yesterday and tell me what is overdue."* This is what turns the agent from a chat and document assistant into a digital office worker that drives the systems the business actually runs on. Setup: [Install the AI ERP ecosystem](https://github.com/Graphene-Lab/AI-ERP/wiki).

- **Text-to-speech that works the moment you run it — no setup, no drivers, no accounts**
  Every archive ships the Kokoro neural TTS engine with its voices and model included, so the
  agent talks immediately — in the terminal, over the API and on the phone — with zero
  configuration. The podcast tool speaks with the same engine, out of the box. GPU is
  automatic too: on machines with an NVIDIA CUDA-capable GPU the engine uses it without any
  manual setup; everywhere else it simply runs on CPU. The engine catalog is designed to
  grow — future engines appear in `/ttsengine`. Full details in the
  [Text-to-speech guide](docs/TTS.md).

## Business management: the agent runs the company's operations

Office work does not stop at the document. The same agent drives the systems a company runs on, under
the company's own rules and permissions, and keeps working when nobody is watching.

### ERP, two ways

- **[AI ERP](https://github.com/Graphene-Lab/AI-ERP) through [ErpTool](https://github.com/Graphene-Lab/ErpTool)** —
  a free, open-source ERP (ASP.NET Core, PostgreSQL) the agent reads and writes as a normal ERP user
  through a JWT-secured API. It runs the **sales cycle** end to end — quote, order, delivery, invoice,
  payment, each step checked against the one before it — the **purchase cycle** — request, purchase
  order, goods receipt, supplier bill matched to order and receipt, payment — plus stock transfers,
  reservations, cycle counts, and reports such as sales by customer and the receivables aging. Every
  company rule and permission still applies, and the agent never writes to the database directly.
- **Odoo Community through [OdooTool](https://github.com/Graphene-Lab/OdooTool)** —
  the free, self-hosted Odoo edition (customers, products, sales orders, invoices, stock, projects)
  driven through Odoo's JSON-2 external API as the configured Odoo user, so access rights, record rules
  and field-level permissions still apply. No Enterprise licence and no odoo.com subscription: one
  installer script brings up PostgreSQL, Odoo 20 Community, AgentBridge and the plugin, and the agent
  is enabled by default.

Paired with the scheduler, the routine runs by itself: *"every morning, invoice what was delivered
yesterday and tell me what is overdue."*

### From the mailbox to the task list

With SMTP/IMAP configured (EMailTool) the agent reads and writes email; a background pass
(EmailWatcher) polls the mailbox during quiet periods, keeps a watermark so nothing is processed
twice, and turns what needs action into tasks in the same task store the scheduler runs from. Before
any model sees a message, a deterministic filter checks sender authentication (SPF, DMARC, DKIM) and
content heuristics: a message scored as phishing is dropped without a model call, and spam, scams or
abusive requests never become tasks. Every closed task leaves a line in an append-only journal — a
minimal company history of what was done — and the agent's chat gets the index of open tasks and
recent closures.

### Reports, research, legal, documents

- **[PowerBITool](https://github.com/Graphene-Lab/PowerBITool)** drives a real Power BI Desktop model:
  tables, measures, charts, dashboards.
- **[LegalAssistantTool](https://github.com/Graphene-Lab/LegalAssistantTool)** grounds legal opinions
  in the Italian civil and criminal codes and the case law that interprets them — article text and
  exact judgment reference with a link to the official source — and refuses to cite a norm or a
  decision that does not exist in its archive.
- **Deterministic memory and the documents area** answer from the company's own archive: invoices,
  contracts, client files, product sheets, technical drawings — terabytes on ordinary hardware, no GPU
  and no cloud index, with the retrieval done deterministically before the prompt reaches the model.
- **The office tools** turn any of it into the finished artifact: Word document, Excel workbook,
  PowerPoint deck or PDF report.
- **MapTool** covers the territory: businesses by category or name, filters, competitor mapping and
  routes for deliveries and technical interventions.
- **TaskScheduler** runs one-shot and recurring jobs (daily, weekly, monthly, cron) with
  suspend/reactivate/remove/update/replan commands in the terminal, and records the outcome of every
  run.

## Team collaboration: people and agents in the same workspace

AgentBridge is the agent of a team, and the team's workspace is
**[Team To Do](https://github.com/Graphene-Lab/team-to-do)** — a trustless collaborative task manager
for Windows, Android and iOS, in six languages. The agent is a **member of the team**: a contact with
its own name (the role it plays toward the boss — *Steward* by default, or the name in the mission),
added by scanning a QR code that `/toolsetup` in the AgentBridge terminal shows on screen.

**The agent as a colleague**

- A task assigned to the agent in Team To Do is copied into the agent's task list with the same title
  and description; the scheduler runs it when it is due.
- At the end of every run the agent writes back a comment with what the task now says; on completion it
  posts the outcome and completes the Team To Do task with that note; a failed run posts the reason.
- The files of the task are attached to the Team To Do task the first time they are seen and again only
  when they change.
- The lifecycle stays in Team To Do: when the boss cancels, archives or transfers the task, or removes
  the agent, the local task follows; a rejected completion reopens the task with the rejection reason.
- The model cannot pause, rename or recur a mirrored task: scheduling and scope remain the boss's
  decision.
- If the router is unreachable the agent keeps its updates queued and sends them when it reconnects.

**Chat with the agent**

A message to the agent is added to the open task (or opens a new one) and gets a short reply in the
user's language. The boss can ask about any open task and the last two closed ones; another member
only about the tasks that concern them; an unknown sender is ignored. Team To Do is privacy-first:
the two address books stay separate and only the Team To Do id crosses over.

**How the team organises the work**

- **Teams with roles** (owner, admin, member), invite links, and the choice between **Simple** mode
  (direct assignment) and **Workflow** mode (inbox, acceptance, approval, rework, with escalation after
  three reworks).
- **Projects** with code, manager, status, period and progress; lists and tasks belong to a project;
  task templates; drag-and-drop order.
- **Tasks** with due date and time, optional start date, priority, estimated minutes, multi-assignee
  state ("3 of 5 completed"), mandatory checklist, comments with mentions, attachments, voice notes,
  stopwatch, multiple reminders, recurring tasks and **reference contacts** — the people the task is
  about, which the agent turns into phone numbers from its address book so that a call from that
  person reaches the task as context.
- **Calendar and reports** — month and week views, my tasks or the whole team, and reports of
  progress, estimated and actual minutes per project and of open, completed, overdue, on time and late
  tasks per member; `.ics` export for any calendar, without the app talking to it.
- **Employee mode** — a PIN restricts a device to executing its assignments: creating or assigning
  tasks, lists, projects, broadcasts and Thank You points are disabled until the boss mode is unlocked.
- **Thank You points** from 1 to 5 with a reputation flower, daily totals for the assignee, details
  reserved to the owner or admin.
- **Trustless by design** — the identity is a secp256k1 key pair with a twelve-word passphrase kept on
  the device; packets travel encrypted and signed through a blind router that keeps no teams, tasks or
  contacts; no Google, Firebase, push SDK, analytics or crash reporter; notifications in-app and by
  email through your own SMTP server.

**At the station and on the telephone**

Two more faces of the same agent complete the workplace:

- **[Operator Panel](https://github.com/Graphene-Lab/Operator-Panel)** — the operator at the work
  station sees the production job, flags quantities done and scrapped and completes the work; machines
  with OPC UA feed live counters and can be commanded, "dumb" machines get manual counters; panels are
  HTML5/JavaScript, built and changed by a coding harness with versions and rollback.
- **PhoneMission** *(separate repository)* — answers or places calls with a
  mission character, keeps a contact card per person updated after every call, and hands the finished
  conversation to the agent; a caller claiming to be the superior must state the access word, and the
  open tasks about the caller reach the next call as deterministic context.

## Why this project does not trust the cloud

In June 2013 *The Guardian* and *The Washington Post* published documents taken from the US National Security Agency by Edward Snowden, a former contractor. He had left the United States for Hong Kong in May 2013 carrying the material, and what he published showed a global surveillance system that collected communications from the servers of the largest internet companies. The reporting won both newspapers the **2014 Pulitzer Prize for Public Service**: these are not conspiracy theories, they are facts established by journalism that the Pulitzer Prize Board judged worthy of the highest award in the field ([PRISM](https://en.wikipedia.org/wiki/PRISM), [Edward Snowden](https://en.wikipedia.org/wiki/Edward_Snowden)).

The program at the centre of that story is **PRISM** (NSA designation US-984XN), started in 2007, whose legal basis was later consolidated in Section 702 of the FISA Amendments Act of 2008. The leaked presentation lists the companies that joined it, with the year each one did: Microsoft (2007), Yahoo (2008), Google (2009), Facebook — today Meta — (2009), Paltalk (2009), YouTube (2010), AOL (2011), Skype (2011), Apple (2012). What was collected came from the companies' own servers: email, chat (voice and video), stored data and files, VoIP, file transfers, video conferencing and social networking details. In Italy the scandal is known as the **Datagate**.

Section 702 was not a one-off: it was extended in 2012, reauthorized in 2018 and reauthorized again in 2024 ([FISA Amendments Act](https://en.wikipedia.org/wiki/FISA_Amendments_Act_of_2008)). Whatever the state of that statute on any given day, the condition that made the collection possible has not changed — **the data sits on someone else's server**, and the owner of that server can read it, hand it over, or be ordered to hand it over.

For AI assistants this is not hypothetical. Cloud assistants keep the conversation on the provider's servers, and there are already documented cases of those conversations reaching the police: in 2025 a 13-year-old in Florida was arrested after asking ChatGPT how to kill a friend (People, Gizmodo); in August 2026 OpenAI alerted the FBI about a man who had described a murder plot to ChatGPT (USA Today); in October 2026 Anthropic reported a Claude user to the police over a threat (Tom's Hardware). Whether a transcript stays private depends on the provider's policy and on the law of its country — never on the user.

**AgentBridge is built for the opposite condition.** The agent, the tools, the documents and the memory run on your machine: there is no account, no cloud copy of your archive, and no transcript on a server that we — or anyone else — can be asked for. A cloud model is contacted only if you choose one, and the GDPR anonymization layer removes names and identifiers before the request leaves the computer. "Trustless" is meant literally: you do not have to trust a provider's promise, because the data is not there to be collected. Intelligence and industrial espionage both begin with a copy of the data held by someone else; this architecture removes that copy.

## The cost of building context for traditional agentic AI compared with AgentBridge’s innovative approach

Processing large volumes of enterprise data to make them usable by an AI agent is a problem of cost, efficiency, and knowledge quality. Increasingly large context windows do not solve the problem: they allow more information to be processed in a single request, but they do not eliminate the costs of reading, processing, and repeating data. On terabyte-scale corpora, continuously transmitting large amounts of information to models can become economically unsustainable.

The difficulty begins already in the preparation phase: heterogeneous documents must be extracted, cleaned, deduplicated, structured, and indexed. Embeddings, storage, indexing, and knowledge updates require additional computational and infrastructural resources, with massive reliance on GPUs and expensive cloud infrastructures. This is where AgentBridge’s first advantage lies: proprietary algorithms make it possible to quickly and deterministically create, with minimal computational effort and without the use of AI or cloud services, a vector for context retrieval. The same advantage applies to the second phase, retrieval: when the agent needs the correct portion of context, retrieval also takes place deterministically, without additional iterations or calls to generative models.

Traditional retrieval architectures such as RAG reduce the need to transmit the entire corpus with every request, but they introduce selection and relevance problems and force the agent to perform multiple iterations to retrieve the content that will form the context, with a consequent increase in token costs and a decrease in responsiveness due to iteration latency. AgentBridge overcomes this scheme: thanks to a non-RAG retrieval architecture based on a dedicated vector read in streaming, context is extracted deterministically before the prompt reaches the agent, without involving AI computation or LLM models. The agent is therefore relieved of the context retrieval task and receives context that is already prepared.

In this way, AgentBridge solves the problem of building and maintaining a semantically rich, reliable, and up-to-date enterprise context without having to continuously reprocess enormous amounts of data in the cloud, with a sharp reduction in costs and full privacy protection. The sustainability of agentic AI depends not only on the model’s capabilities, but above all on the efficiency of the architecture that prepares, organizes, and makes knowledge available. We have published benchmark tests that honestly demonstrate its effectiveness; however, in line with the “Trustless” principle, we encourage independent researchers to test the performance and validity of our innovations firsthand.

## Your documents area: the company's brain and memory

Think of the documents area as your company's brain. It is a simple folder on disk — nothing special, just a place where your files already live. Whatever you put in it, the AI can read, remember and use: contracts, invoices, client files, product sheets, emails, spreadsheets, technical drawings... everything. It does not matter how much data you have or how big the files are: the more you store, the smarter your AI becomes, because it answers using *your* real documents, not guesses. You never upload anything into the chat — you just keep working with your normal folders, and the AI reaches into them directly.

### How to configure the documents area

1. Open AgentBridge and type `/setup` (menu **Settings → Main settings**).
2. In the **General** tab, set **Documents path** to the folder that holds your documents. The default is your personal Documents folder — you can change it at any time.
3. Press **Save**. AgentBridge starts reading that area in the background: the first indexing of a large archive takes a few minutes, but you can keep working while it runs.
4. From now on, ask the AI anything about your documents — it searches the whole area and answers from your data. If you move to a different folder, just change the path again: AgentBridge automatically re-indexes the new area.

### How to configure the LLM provider and API keys

1. Open AgentBridge and type `/setup` (menu **Settings → Main settings**).
2. In the **LLM & Providers** tab, pick the active provider; use **Add…** / **Edit…** to
   create or edit a provider. The provider dialog includes an **API key** field (masked on
   screen) — every cloud provider (DeepSeek, Z.ai, Gemini, Anthropic, …) needs its key;
   local providers (Ollama, ExLlamaV2, bridges on `localhost`/`127.0.0.1`) leave it empty.
3. Press **Save**. Keys are stored per-provider in `providers.json` next to the executable
   (the single source of truth, excluded from updates) — you can also edit that file
   directly. The manual ([§3 — Configure the JSON files](docs/MANUAL.md#3-configure-the-json-files))
   documents every field.

## What AgentBridge is — and what it is not

AgentBridge is not meant to be read as a traditional harness: its concept is different from the
others and, as of this writing, it has no real equivalent. **It is not a coding agent**, and its
sandbox does not even allow writing code. Where other products propose vibe coding — solutions
produced by the AI from a prompt — we deliberately do not offer the solution, because vibe coding
is not a replacement for traditional software engineering, and as commonly written it shows
problems that experts know well. Building the applications that automate a company with vibe
coding is work for IT specialists; it is not the purpose of AgentBridge.

A business owner cannot and must not put employees to writing code from prompts. He must give them
the instrument to automate the company, and AgentBridge is that instrument: the automation is
already made. It is an agent specialised in office work, safe by design, which does not damage
anything even when it is given to someone with no technical skill.

The simplest automation it offers: prepare the documents that form the company context and place
them in a folder the agent can read, then describe, one by one, the work each hypothetical employee
must do — at what time and with what recurrence. The agent plans the work, and the work is carried
out as requested and when requested, with tools made for office work. Particular cases can be
covered by plugins written for them, but that is not the standard case, because AgentBridge already
ships every tool standard office work needs — including the automation of the management systems
(ERP) it supports.

The employee who does that work at a certain hour of the morning can be replaced by an agent
instructed in words, with the same information that employee holds: it answers requests coming from
outside and gives assistance whenever the context material contains the right company information.

If we published comparisons with other systems, it is because the public asks for them, not because
those are analogous products. AgentBridge does not require tinkerers, nerds or programmers to be
used, and it is something a business owner can trust and hand to the person in the company
responsible for automation — without handing the company's secrets to a third party, thanks to the
combination with AI models running locally inside the company's own infrastructure.

## Comparison with Main Alternative Products

AgentBridge belongs to the category of **personal AI agent assistants**. The table is an honest,
feature-by-feature comparison with the closest alternatives in that space.

| **Aspect** | **AgentBridge** | **OpenHuman** | **Claude Cowork** | **OpenClaw** | **Hermes Agent** |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **One‑line positioning** | Self‑hosted AI personal assistant built to **replace humans in office work** — chat terminal and OpenAI‑compatible server in one process, at the centre of an **ecosystem** that also runs the company's operations and the team's work | Personal AI super‑intelligence – desktop "AI workstation" | AI colleague bringing Claude Code to non‑technical knowledge work | "Digital employee" – autonomous agent from chat to execution | Self‑evolving agent with built‑in learning loop |
| **Developer / backer** | Andrea Bruno (Graphene‑Lab) | tinyhumansai team | Anthropic | Peter Steinberger | Nous Research |
| **Open‑source / license** | ✅ Open‑source (**AGPL v3.0**) — core and plugin tool engine fully open | ✅ Open‑source (GNU) | ❌ Proprietary | ✅ Open‑source (MIT) | ✅ Open‑source (MIT) |
| **Target audience** | Businesses & professionals who want to automate **real office work** on their own hardware; privacy‑sensitive individuals | Knowledge workers who want out‑of‑the‑box UX & data sovereignty | Paid Claude users (Mac/Windows) needing complex file tasks | Developers & tech enthusiasts seeking flexibility & control | Developers & technical users wanting a long‑term self‑improving assistant |
| **Ease of setup** | **Low** – one self‑contained archive (no .NET install) or one‑line installer; run the executable and chat | **Low (UI‑first)** – graphical desktop, one‑click OAuth | **Medium** – requires Claude desktop app | **High (CLI‑first)** – terminal, API keys, manual config | **High (CLI‑first)** – command‑line install & config |
| **Key differentiator** | **Deterministic memory** (never forgets, zero wasted recall) + **structural sandbox** enforced by code, not prompts; one process = TUI + OpenAI API + MCP; **an ecosystem that runs the business** — ERP (AI ERP, Odoo), Power BI, legal, Team To Do, PhoneMission, Operator Panel | Proactive pre‑loading; **Memory Tree** (hierarchical KG); TokenJuice compression (up to 80% cost saving) | Cloud‑persistent sessions (tasks continue after device close); sub‑agent coordination | Powerful execution (files, code, browser); 20+ messaging channels | **Closed learning loop** (creates/refines skills); cross‑session FTS5 memory |
| **Memory system** | **Proprietary Deterministic Memory** – indexes people, facts, documents, style & sessions into your own folders; exact‑context retrieval, no model re‑elaboration | **Memory Tree** – local SQLite + Obsidian‑compatible Markdown vault | **Projects** – persistent, isolated workspaces | Layered memory (transient, short‑term, long‑term, procedural) | Agent‑curated memory with periodic reminders & cross‑session recall |
| **Tools / integrations** | DocumentTool (Word), SpreadsheetTool (Excel), PresentationTool, OfficeTool, OfficeSupportTool, PDF reports, podcasts, WebTool, EMailTool (own SMTP/IMAP), FileTool, GitTool, TaskSchedulerTool, MapTool, FreeCADTool (parametric 3D CAD), ErpTool (AI ERP), OdooTool (Odoo Community), PowerBITool (Power BI), LegalAssistantTool, PhoneMissionTool (telephony), OperatorPanelTool (shop floor); MCP connector + any OpenAI client | 118+ third‑party services (one-click); built‑in web search, code tools | Local file ops (read/edit/create); spreadsheets & presentations | Plugin‑based skills; built‑in sandbox | Multi‑channel messaging (Telegram, Discord, etc.); cron‑like scheduled tasks |
| **Business management** | **ERP end to end** — AI ERP (ErpTool) and Odoo Community (OdooTool) driven under the ERP's own permissions: sales and purchase cycles, stock, invoices, payments, reports; mailbox polled into tasks; recurring scheduler with a closed-task journal; Power BI models (PowerBITool); cited legal opinions (LegalAssistantTool); deterministic memory over the company archive | No ERP, mailbox-to-task, BI or legal workflow documented | No ERP, mailbox-to-task, BI or legal workflow documented | No ERP, mailbox-to-task, BI or legal workflow documented | No ERP, mailbox-to-task, BI or legal workflow documented |
| **Team collaboration** | **People and agents in one workspace** — Team To Do: teams with roles, projects, approval and rework workflow, comments, chat with the agent, reports per member and project, employee mode with PIN, Thank You points, end-to-end encryption; the agent is a team member with its own identity | No shared task platform documented | No human team workspace documented (sub-agent coordination only) | No team task platform documented | No team task platform documented |
| **Shop floor / production** | Production jobs with steps, stations, quantities, dependencies and OPC UA telemetry; the operator works on Operator Panel (browser, Windows/Linux desktop, Android) and panels are built and versioned by a coding harness with rollback | Not documented | Not documented | Not documented | Not documented |
| **Telephony** | SIP endpoint in the host (DTMF PIN, allow-list, outgoing calls, voice conversation) + PhoneMission missions that answer or place calls, keep contact cards and hand transcripts to the agent as tasks | Not documented | Not documented | Messaging channels (Telegram, Discord, etc.); no voice telephony documented | Not documented |
| **Platform support** | Self‑hosted: Windows x64, Linux x64/ARM64, macOS (Intel / Apple Silicon); mini‑PC & edge class (RK3588 → Ryzen AI Max+ 395) | Desktop: macOS, Linux, Windows | Desktop: macOS, Windows; Web, mobile (iOS/Android), Chrome sidebar | Self‑hosted (local or private server) | $5 VPS, GPU clusters, serverless |
| **Pricing model** | **Free** & fully open‑source (**AGPL v3.0**) — no subscription, BYOK/BYOM | **Freemium** – free OSS + optional unified subscription (auto‑routing) | **Subscription** – included in Claude Pro ($20/mo) and Max ($100–200/mo) | **100% free** – open‑source, BYOK | **100% free** – open‑source, BYOK |
| **Security / privacy** | **Local‑first & trustless** – files, memory and the agent run on your machine; fully offline with a local model; GDPR‑ready anonymisation before any cloud model call; structural sandbox | **Local‑first** – data encrypted locally, fully offline capable | Folder‑level authorisation; commercial hosted service | **Local‑first** – all data on your machine, offline capable | Self‑hosted – full data sovereignty |
| **Where execution happens (trust model)** | **On your machine** – agent loop, tools, files and memory run locally; a cloud model call happens only if you choose one (anonymised); **no vendor cloud can reach your data** | Hybrid – app & data on your device, but inference defaults to **routed cloud models**; one‑switch Privacy Mode forces on‑device (Ollama, LM Studio, MLX) | **Anthropic cloud** – desktop agent acts on granted local folders; web/mobile tasks execute in Anthropic's cloud (or your Bedrock/Vertex/Foundry); permissioned, **not trustless** | **On your machine** – local Gateway, state on your device; hosted or local model providers; sandboxing opt‑in | **On your infrastructure** – local, Docker, SSH, serverless; BYO keys or local Ollama for full privacy |
| **End‑to‑end office deliverables** | **Built‑in from a plain prompt** – invoices & contracts (DOCX), spreadsheets with charts (XLSX), detailed PDF market/financial reports, slide decks, podcasts (MP3 + RSS feed) | Consumes documents & email into memory; no native finished‑document generation claimed | Creates & edits real Word, Excel, PowerPoint, PDF files in the folders you grant — not templated business documents from your own archive | File read/write & shell; office‑document production is not a built‑in core feature | Not a built‑in core feature – general file/shell/automation skills |
| **Headless control / API** | ✅ Native `POST /v1/chat/completions` on `localhost` — any OpenAI SDK, script or bot drives the same agents; native MCP connector included | Desktop app; no local OpenAI‑compatible server documented | Hosted product – no local OpenAI‑compatible endpoint for consumers | CLI, local Gateway & chat channels; no OpenAI‑compatible server documented | CLI/terminal + remote backends; no OpenAI‑compatible endpoint documented |

> **Why AGPL v3.0?** The choice is deliberate. Permissive licenses (MIT/Apache) let anyone take a
> community's work, close it, and run it as proprietary software or a proprietary service. AGPL v3.0
> bans that *enclosure*: any derivative work — including one offered over a network (section 13) —
> must stay open source. Nobody wants to contribute to a project that someone else will lock up
> somewhere else. AGPL keeps the work of this community the work of this community, while still
> granting the four freedoms (use, study, modify, share) and leaving full room for business — as long
> as the code stays open.

## What you can do with it

- **Chat with AI agents from the terminal** — streaming replies, `@` file attachments,
  prompt history, sessions, all in a full-screen UI with a command palette.
- **Multilingual UI** — the terminal UI runs in the system language when supported
  (English, Italian, French, Spanish, German, Russian) and falls back to English otherwise;
  system messages from the orchestrator are localised too (see [docs/TUI.md](docs/TUI.md#localisation)).
- **Open the web GUI in one keystroke** — `/web` (menu **Web → GUI**) launches the Giraffe AI
  web client in the browser, already connected to this server (the client installs itself next
  to the executable on first run from its latest GitHub release and stays up to date).
- **Expose the agents as a local OpenAI server** — point any OpenAI client at
  `http://localhost:5290/v1` and it drives the agents without modification (see the
  [manual](docs/MANUAL.md#connecting-a-client-to-localhost)).
- **Expose the agents through the native MCP connector** — use standard MCP clients with
  the same runtime already used by terminal and OpenAI API flows (technical setup in
  [manual](docs/MANUAL.md#mcp-connector-standard-json-rpc)).
- **Switch the LLM on the fly** — DeepSeek, Z.ai, Gemini, Ollama, ExLlamaV2 and more, with
  a context-window guard that refuses an overflow and explains why.
- **Per-provider agent interaction mode** — each provider can drive the agent tools via the
  JSON tool-calling API (`API`) or the application CLI (`CLI`), or leave it `Default` (CLI
  for small models, API for large ones). Set it in the provider dialog under **Settings →
  Main settings**; the active mode is shown on the status page and reported by `GET /v1/models`
  as `interaction_mode`.
- **Configure models & providers from the UI** — `/setup` (alias `/modelsetup`, menu
  **Settings → Main settings**) adds, edits or removes providers, picks the persistent
  **default provider** new chats start from, sets the per-provider API keys, SMTP/IMAP and
  documents path — no JSON editing required.
- **Voice in the terminal** — dictate from the server microphone (Windows; the release
  ships the speech-recognition component) and hear the replies spoken by Kokoro neural
  TTS, in the UI and over the API.
- **SIP telephony** — the server becomes a phone endpoint: auto-answer behind a DTMF PIN
  (3 attempts, 24 h lockout), outgoing calls, and full voice conversations with the agents
  over RTP (whisper STT + Kokoro TTS). See [docs/sip.md](docs/sip.md).
- **Telegram chat** — private-chat messaging with the agents, attachments both ways,
  allow-list access control and TUI-guided first login (WTelegramClient userbot).
  See [docs/telegram.md](docs/telegram.md).
- **Upload-and-attach files** — documents and images converted to Markdown server-side,
  attached to chat requests as `file_ids`.
- **Agents with tools** — web, search, research, document, spreadsheet, office, email and
  multi-files sets; pick the right tools per chat with `/tools` (alias `/agent`) or the API
  `model` field
  (any custom tool combination via the additive `tools` field).
- **Run the company's operations** — ERP through ErpTool (AI ERP) or OdooTool (Odoo Community):
  quotes, orders, deliveries, invoices, payments, purchases, stock, reports; mailbox polled into
  tasks; recurring jobs; Power BI models; cited legal opinions.
- **Work as a team** — Team To Do: the agent is a member of the team, takes assigned tasks, comments,
  chats, reports progress and completes them; approvals and rework; employee mode with PIN; reports
  per member and project.
- **Run the shop floor** — OperatorPanelTool sends production jobs (steps, stations, quantities,
  dependencies, OPC UA telemetry) to Operator Panel; the operator flags done and scrapped and
  completes; panels are built and versioned by a coding harness.
- **Answer the phone** — PhoneMission answers or places calls, keeps a contact card per person and
  hands the finished conversation to the agent; the open tasks about the caller reach the next call.
- **One conversation everywhere** — messages from the terminal go through the exact same
  endpoint any client uses, so you can chat in the TUI while a script keeps driving the
  agents on the same port, simultaneously.
- **Map tool** — this tool represents a versatile solution for exploring the surrounding territory, offering professionals and individuals the ability to access detailed geographic information with remarkable simplicity. For businesses, it becomes a valuable strategic ally, enabling the identification of specific commercial activities in any geographic area while supporting market analysis through the mapping of competitors and services present in a given region. Sales teams can leverage it to generate new business contacts, while corporate logistics benefits from optimized route planning for deliveries or technical interventions. For private users, the tool transforms into a daily guide for discovering restaurants, pharmacies, ATMs, parks, museums, and tourist attractions nearby, facilitating the search for essential services and leisure venues. The platform supports various search methods: category-based search allows quick identification of all establishments of a particular type, while name-based search enables finding a specific place by typing its address or business name. An advanced search function applies precise filters, such as locating restaurants with a specific cuisine type, wheelchair-accessible facilities, or establishments open 24 hours a day. Route calculation completes the experience by providing detailed driving directions with distances and travel times, adaptable to different transportation modes including driving, cycling, or walking. With global coverage extending to every country worldwide, this search engine proves to be a powerful and reliable tool both for those making strategic business decisions and for those simply looking for a good restaurant or essential service nearby.
- **Legal assistant tool** — professional legal opinions and consultations, not generic answers: [LegalAssistantTool](https://github.com/Graphene-Lab/LegalAssistantTool) grounds every statement in a verifiable body of law — the Italian civil and criminal codes, article by article — correlated with the case law that interprets them, quoting the article text and the exact judgment reference with a link to the official source, and it refuses to cite a norm or a decision that does not exist in its archive. Ask the agent for an opinion on a concrete case, attach the documents, and the answer comes back reasoned and cited — optionally turned into a formal Word document by the office tools. Other jurisdictions can be added on request.

## Quick start

Run the one-line install above — or download the archive for your platform from the
[Releases page](https://github.com/Graphene-Lab/AgentBridge/releases), extract and run
`agent.exe` / `agent`.
No .NET installation needed; each archive already includes the Kokoro TTS voices and model,
so text-to-speech works on the first run with nothing to configure.

```bash
curl http://localhost:5290/health   # {"status":"healthy","timestamp":"..."}
```

The full step-by-step guide — installation, JSON configuration, the terminal UI and how a
client connects to localhost — is in the **[user manual](docs/MANUAL.md)**.

## Use AgentBridge as an MCP server

AgentBridge **is** a Model Context Protocol server: the same process that runs the agents
speaks MCP at **`POST http://localhost:5290/mcp`** (JSON-RPC 2.0, `initialize` /
`tools/list` / `tools/call`). Any MCP host can drive a local AgentBridge through the single
tool `agent_run`. There is nothing extra to install: start AgentBridge as usual and the
endpoint is already listening.

| Host | How to connect |
|---|---|
| **VS Code / GitHub Copilot** | Add `http://localhost:5290/mcp` as an HTTP MCP server — `MCP: Add Server → HTTP` from the Command Palette, or copy the ready-made [`examples/vscode-mcp.json`](examples/vscode-mcp.json) into `.vscode/mcp.json` |
| **Claude Desktop** | Install the `agentbridge-mcp.mcpb` extension from the [latest release](https://github.com/Graphene-Lab/AgentBridge/releases/latest) (Settings → Extensions → Advanced settings → Install extension). It is a small Node.js bridge that exposes the local endpoint over stdio and needs Node.js 18+ |
| **Any stdio-only MCP client** | Run the same bundle yourself: `node <bundle>/index.js` with `AGENTBRIDGE_URL=http://localhost:5290/mcp` |
| **Any MCP client with HTTP support** | Point it at `http://localhost:5290/mcp` |
| **Docker** | `docker run -d -p 127.0.0.1:5290:5290 -v agentbridge-data:/app/PersistentData ghcr.io/graphene-lab/agentbridge:latest` — the image carries the same tree as the Linux archive (see [docs/MCP.md](docs/MCP.md#run-it-in-a-container)) |

`agent_run` takes `prompt` (required) and optionally `model`, `llm_provider`,
`max_iterations` and `session_id`: one autonomous run per call, using every tool the agent
has enabled. The agent keeps working even if the client goes away.

[![Official MCP Registry](https://img.shields.io/badge/Official%20MCP%20Registry-io.github.Graphene--Lab%2Fagentbridge-6f42c1)](https://registry.modelcontextprotocol.io/v0.1/servers?search=io.github.Graphene-Lab%2Fagentbridge)

AgentBridge is listed on the **Official MCP Registry** as
`io.github.Graphene-Lab/agentbridge`, with two ways to install it: the `agentbridge-mcp.mcpb`
stdio bundle and the `ghcr.io/graphene-lab/agentbridge` container image, both refreshed by every
release. The protocol reference, the per-host setup and the troubleshooting steps are in
**[docs/MCP.md](docs/MCP.md)**. New to all this? The guide
**[Using AgentBridge from the AI app you already use](docs/guide/16-Using-AgentBridge-From-Your-Own-AI-App.md)**
explains the connection in plain language, and what has to be configured inside AgentBridge (the
model and the documents area) before any client can get real work done.

## Planned work: the deterministic scheduler console

An agent can schedule one-shot or recurring jobs with the built-in TaskScheduler tool. The plans are saved as JSON, they survive a restart, and each run is a normal agent chat. This is how the office work keeps going without a person starting every task.

The terminal UI adds a deterministic console for those plans. Type `/taskscheduler` and it prints a table: id, task, next run, recurrence, state and instruction. The command never goes to the model, so the answer is always the same.

Every input that starts with `/` is a command, and the host handles it. An unknown command returns an "unknown command" note instead of a chat reply.

| Command | Effect |
|---|---|
| `/taskscheduler` or `/taskscheduler list` | Show the table of scheduled tasks |
| `/taskscheduler suspend <id\|name>` | Pause a task; the definition and the run history are kept |
| `/taskscheduler reactivate <id\|name>` | Resume a paused task |
| `/taskscheduler remove <id\|name>` | Remove the task, keep its run logs |
| `/taskscheduler delete <id\|name>` | Remove the task and its run logs |
| `/taskscheduler update <id\|name> <instruction>` | Replace the instruction the task executes |
| `/taskscheduler changeplanning <id\|name> [time=HH:mm] [days=Mon,Wed] [interval=hours|none] [repeat=true\|false] [start=yyyy-MM-dd] [end=yyyy-MM-dd] [dayofmonth=N] [dayofyear=N]` | Change the recurrence; only the keys you pass change |

The id is the number in the first column, so a long task name is never needed. A name can also be used, in quotes when it contains spaces.

## The tool store: the niche tools, on request

The tools everyone can use ship with the app. The niche ones — a legal assistant, a CAD bridge, an ERP connector — live in a public catalog and are installed only by the people who need them. `/store` lists them with the description, the version and whether they are already installed; `/store install <name>` downloads the plugin into `Tools/` and the host loads it within 30 seconds. The catalog is a single JSON file in [Graphene-Lab/AgentBridge-PluginStore](https://github.com/Graphene-Lab/AgentBridge-PluginStore): a new tool is one pull request away, and hosting it costs nothing.

## The ecosystem at work: an AI-run MES, from a phone call to the shop floor

The pieces described under [Business management](#business-management-the-agent-runs-the-companys-operations)
and [Team collaboration](#team-collaboration-people-and-agents-in-the-same-workspace) are not separate
stories: together they run a small company's production as a **basic MES (Manufacturing Execution
System) managed by the AI**. A MES is the layer between the customer order and the work at the
station: it decides what has to be produced, where and how much, and follows the execution. Here that
layer is the agent and its tools.

| Application | Its part in the ecosystem |
| :--- | :--- |
| **PhoneMission** *(separate repository)* | Answers and places phone calls, transcribes them and hands them to the agent: a customer ordering bread, a supplier confirming a delivery, a request that leaves something to do |
| **[Team To Do](https://github.com/Graphene-Lab/team-to-do)** | The team workspace: tasks assigned to the agent by people, approvals and rework, comments, chat with the agent; the agent works on a task when it is due and writes back what it did |
| **[OperatorPanelTool](https://github.com/Graphene-Lab/OperatorPanelTool)** | The plugin that turns a production task into a job — steps, station, quantity, unit, machine, OPC UA telemetry nodes — and follows it |
| **[Operator Panel](https://github.com/Graphene-Lab/Operator-Panel)** | The app at the station: it shows the job to the operator (in a browser, as a desktop app on Windows or Linux, or on an Android tablet) and the operator flags what is done or scrapped; OPC UA machines, when present, feed live counters and can be commanded, on a "dumb" machine the panel shows manual counters; panels are HTML5/JavaScript and can be changed by a coding harness inside Operator Panel, on the agent's request, with versions and rollback |

```mermaid
flowchart LR
    CALL["PhoneMission<br/>a customer calls and orders"]
    AGENT["AgentBridge<br/>the AI agents: understand, plan, decide"]
    TTD["Team To Do<br/>tasks assigned to the agent, progress"]
    TOOL["OperatorPanelTool<br/>the job: steps, station, quantities"]
    PANEL["Operator Panel at the station<br/>the operator flags the work"]
    MACHINE["OPC UA machine or oven<br/>counters, state, commands"]
    CALL -->|"transcript: is there something to do?"| AGENT
    AGENT -->|"a task for the agent"| TTD
    TTD -->|"the agent works on the task when it is due"| AGENT
    AGENT -->|"create_job: the production cycle"| TOOL
    TOOL -->|"the job appears at the station"| PANEL
    PANEL -->|"progress, completion, telemetry"| TOOL
    TOOL -->|"the task is updated and closed; next station for a multi-step cycle"| TTD
    PANEL <-->|"subscription values; start commands"| MACHINE
```

What was verified to work end to end:

- **an order from the phone to the finished job** — the *Bottega del Dolce* simulation: the task
  left by a triaged phone order becomes a production job (grissini, focacce, panini), the job
  reaches the bakery station's Operator Panel, the operator flags progress and completion, the task
  stays open describing the progress and is closed with the outcome;
- **a multi-station cycle** — when the first station finishes, the follow-up task for the next
  station (assembly → painting) is created and due for the scheduler, which runs it when no other
  agent is working;
- **the real app against the real tool** — pairing with the QR code or with the beacon on the local
  network, the job on the panel, "+" and "Complete" reaching the tool and the task (browser test and
  a real Android tablet);
- **OPC UA** — the panel reads, writes and subscribes to a machine (tested against a simulated PLC)
  and, when the machine disconnects, shows the data as stale and reconnects on its own;
- **the coding harness** — the harness loop was verified end to end against a test model endpoint
  (it writes a panel, validates it and saves a new version); the same harness changes panels on the
  agent's request.

### From a basic MES to a complete one

Activating the ERP plugins — for example **[OdooTool](https://github.com/Graphene-Lab/OdooTool)**,
already available and offering several useful modules — turns the basic MES into a complete one:
the same agent reaches the company's ERP side as well. How far that goes will be described later,
after specific advanced-MES case studies.

The cross-repository map of the ecosystem — the plain-language description with its diagram, the
technical one, and the MES page — lives in the PhoneMission repository (`docs/ecosystem.md`,
`docs/ecosystem-technical.md` and `docs/mes.md`).

## Books about AgentBridge

Six free books published on GitHub tell the story around this product; AgentBridge is the tool at
their centre, not a mention in passing.

| Book | Languages | What it is, and AgentBridge's part |
| :--- | :--- | :--- |
| **[Automate Your Business with AI](https://github.com/Graphene-Lab/automate-your-business-with-ai)** — *A No-Jargon Guide to the Future of Work* | EN · IT · FR · ES · DE · RU | The plain-words book for business owners: what AI is, how to keep data safe, how to run a first pilot. **Every automation in it is done with AgentBridge** — documents, spreadsheets, email, research, presentations and scheduled tasks — and the chapters on the ecosystem show AgentBridge as the assistant at the centre of a small AI-run MES |
| **[Automating the Enterprise with AI and Odoo](https://github.com/Graphene-Lab/automating-the-enterprise)** | EN · IT · FR · ES · DE · RU | A small company automated with Odoo Community and **AgentBridge**: installation, ERP configuration, the assistant at work and 59 verified prompts, from a real installation. AgentBridge, through the OdooTool plugin, is the assistant that reads and writes inside the ERP |
| **[The Data Analyst Who Pretends to Work](https://github.com/Graphene-Lab/the-data-analyst-who-pretends-to-work)** | EN · IT · FR · ES · DE · RU | What a data analyst really does, from dirty data to dashboards with Microsoft Power BI. **AgentBridge drives PowerBITool on a real Power BI Desktop model**: every table, measure and chart in the book was produced by the tool, not typed by hand |
| **[MES in the Era of Industry 6.0](https://github.com/Graphene-Lab/mes-in-the-era-of-industry-6-0)** — *The Entire Production Process Managed by AI* | EN · IT · FR · ES · DE · RU | The manufacturing execution system gives up recording and hands decisions to an agent. **The agent described in these pages is AgentBridge** — private industrial cloud, a per-company MES-Tool plugin, deterministic memory, a telephone, a document engine and an ERP handshake — tested in ten factories |
| **[Industry 6.0](https://github.com/Graphene-Lab/industry-6-0)** — *From the Intelligent Machine to the Autonomous Office* | EN · IT · FR · ES · DE · RU | From the intelligent machine to the autonomous office: the factory that perceives, decides and acts. **AgentBridge is the agent that runs at the edge** — on ARM64 hardware, in an edge-to-cloud maintenance loop where a work-order agent turns a remaining-life estimate into a scheduled intervention, with voice and terminal on the machine |
| **[The Sixth Industrial Revolution](https://github.com/Graphene-Lab/the-sixth-industrial-revolution)** — *The Last Industrial Revolution That Will Involve Human Beings* | EN · IT | From the first steam engine to the office that keeps working after the lights go out: edge AI, the private zero-knowledge cloud, deterministic AI and the agentic office on the factory floor. **AgentBridge is the agentic assistant the book points to** — the tool, it says, that makes the "office at midnight" real |

## Documentation

> **This README is only the opening presentation.** It gives the idea of the product and its main abilities. The repository carries the complete documentation: architecture, configuration, every command and endpoint, the benchmark method and its results. Read it before judging or evaluating the project — a summary cannot show how the parts fit together, or how the claims were measured.

| Document | Audience / contents |
|---|---|
| [User manual](docs/MANUAL.md) | **Start here.** Install, configure the JSON files, use the terminal UI, connect a client |
| [How AgentBridge works](docs/guide/00-How-It-Works.md) | Plain-language basics: what an AI agent is, what its tools are and how to enable them, the documents area, attachments |
| [Running the business](docs/guide/17-Business-Management.md) | Plain-language guide to ERP (AI ERP, Odoo Community), the mailbox that becomes tasks, reports, legal opinions and maps |
| [Working with a team](docs/guide/18-Team-Collaboration.md) | Plain-language guide to Team To Do: the agent as a team member, pairing with `/toolsetup`, chat, Operator Panel and PhoneMission |
| [Text-to-speech](docs/TTS.md) | The two TTS engines, what each machine supports, platform prerequisites (Windows/Linux/macOS) and troubleshooting |
| [Terminal UI reference](docs/TUI.md) | Every command, shortcut and mouse action |
| [HTTP API reference](docs/API.md) | All endpoints: chat, sessions, LLM switching, TTS, voice, files, MCP connector |
| [MCP server](docs/MCP.md) | Use AgentBridge from VS Code/Copilot, Claude Desktop or any MCP client: endpoint, `agent_run`, the registry entry, troubleshooting |
| [SIP telephony](docs/sip.md) | Phone-gate the agents: config, PIN/allow-list security, NAT/trunk, STT deployment |
| [Telegram chat](docs/telegram.md) | Connect the agents to Telegram: config, first login, allow-list, attachments |
| [Architecture & operations](docs-dev/ARCHITECTURE.md) | *(developers — not shipped)* Launch modes, configuration keys, build & publish, project layout |
| [Releases & NuGet pipeline](docs-dev/RELEASING.md) | *(developers — not shipped)* how updates and releases work |
| [Full architecture diagram](diagram.md) | *(repository)* Mermaid component map of the whole system — every node names the source file behind it |

The user guides above (`docs/`) ship next to the executable in every release archive;
the developer guides (`docs-dev/`) stay in the repository only.

## Support

Support is available **24 hours a day, 7 days a week**, through tickets in the GitHub
[issues](https://github.com/Graphene-Lab/AgentBridge/issues) of this repository. Our team
activates immediately: we solve problems, give suggestions, and offer highly qualified
professional support.

The agent can do it too, on request: ask it to report a malfunction or to request a feature and
it opens the issue itself, with the description already written, so nothing is lost between the
person who found the problem and the team who has to solve it. Every issue opened this way is
investigated immediately. How the reporting works — and how to switch it off — is in
[agent reporting](docs/agent-reporting.md).

## How it works

`AIOrchestrator` is a .NET library — it cannot run alone. AgentBridge hosts it and exposes
its chat pipeline as a standard web API. **One process. Your machine. Your agents.** How the
pieces fit together, and why the agent calls libraries instead of MCP servers, is described in
[the architecture section](#the-architecture-one-solution-and-everything-in-it-is-a-plugin).

**Why .NET.** .NET is open source — MIT license, developed in the open at
[github.com/dotnet/runtime](https://github.com/dotnet/runtime) — and the same code runs on
Windows, Linux and macOS. It is also a multi-language platform: C#, F#, Visual Basic .NET and
many other languages compile to the same assembly format (Common Intermediate Language), so a
tool written in one language loads and runs next to a tool written in another.

To say it plainly: .NET is not — and probably will never be — the main language for deep-learning
research or for training models. There Python keeps an overwhelming advantage, thanks to
libraries such as PyTorch and TensorFlow. The picture changes for applied AI and for putting a
model into production: there .NET has been building a serious and credible ecosystem, and that is
the part of the work this project covers.

```mermaid
flowchart LR
    subgraph Clients["You — however you prefer"]
        A["Terminal UI<br/>(/tools)"]
        B["Any OpenAI client<br/>(SDKs, bots, scripts)"]
        C["Web GUI"]
    end
    subgraph Server["AgentBridge — one process on your machine"]
        API["OpenAI-compatible API"]
        AGENT["Your agents<br/>AgentHarness + tools"]
    end
    subgraph Models["Your models"]
        LOCAL["Local<br/>Ollama · ExLlamaV2<br/>DeepSeekBridge"]
        CLOUD["Cloud<br/>DeepSeek · Z.ai<br/>Gemini · Anthropic"]
    end
    A --> API
    B --> API
    C --> API
    API --> AGENT
    AGENT --> LOCAL
    AGENT --> CLOUD
```

**The agents do the work — locally, under your control:**

```mermaid
sequenceDiagram
    autonumber
    participant U as You (TUI / client)
    participant A as Agent (on your machine)
    participant T as Tools (web · search · docs · sheets · email)
    participant M as LLM (local or cloud)
    U->>A: "Analyse the market, draft the report"
    loop Agent loop — plan, act, verify
        A->>M: next step?
        M-->>A: call the web tool
        A->>T: gather the data
        T-->>A: sources found
        A->>M: reason over the result
    end
    A-->>U: PDF report ready
```

**Your data stays yours.** Agents run on your machine inside an application-level sandbox;
only the model call leaves it — and only when you pick a cloud provider. With local models,
nothing leaves at all.

**Built for one machine you own — not for a cloud cluster.** Most agent frameworks are designed
for a data centre: they run several agents in parallel, each on its own API connection, and pay
per token. AgentBridge targets the opposite case — a private assistant on the computer you
already have (an office PC, a mini-PC, or a machine like the
[Ryzen AI Max+ 395](https://github.com/Graphene-Lab/Ryzen-AI-Max-395-SUPERFAST) setup this
project is tested on), very often with a local model. That goal drives two decisions. They are
honest trade-offs for that goal, not universal truths:

- **One agent at a time — no parallel fan-out.** A local model has one set of weights and one
  KV cache. Parallel branches share them, so they do not really run at the same time: they
  evict each other's cache, and the delays grow far worse than doing the same work one step
  after the other. Parallel agents also multiply token use several times over, because every
  branch re-sends the shared context — the resource we have the least of. Complex work is
  delegated to a **subagent that runs in sequence**, with its own isolated context.
- **A small tool surface on every turn.** The tool list is part of the prompt prefix, and the
  prefix is what the model caches (and, with a local model, re-reads into VRAM). So the agent
  in front keeps only the **system tools** — file, git, scheduled tasks, web, email — which
  answer simple requests immediately; the **plugin tools** (Word, Excel, PowerPoint, PDF, CAD,
  podcasts, maps…) reach the model through the subagent, only when complex work needs them.
  Measured on the full 9-plugin set, the tool list sent on every turn falls from 146,330 to
  32,122 characters (**−78 %**), while the plugin tools stay fully reachable.

If you run on a cloud cluster with per-request billing, a parallel design can be the better
choice — we do not claim otherwise. But for a private assistant on hardware you own, keeping
one model busy and the prompt prefix small is what makes it usable.

**Full component map.** The simplified view above is one slice of the system. The complete
architecture — every module, the source file behind it and the connections that really
exist between them (terminal UI, HTTP API, the OfficeManager web office, Telegram and SIP
bridges, shared session store, plugin loader, update services and the AIOrchestrator
engine) — is in the [architecture diagram](diagram.md).

# The Story Behind AgentBridge

AgentBridge was created by Andrea Bruno, an AI pioneer whose work spans several areas of artificial intelligence, from machine learning experiments dating back to the 1990s to the development of automated systems operating on the internet.

One example of his early work is an experimental chess engine designed to learn from games rather than relying exclusively on brute-force search ([First AI Implementation](https://github.com/Andrea-Bruno/First-AI-Implementation)). His research also explores the historical development of the ideas and algorithms behind modern large language models ([Who Invented LLM](https://github.com/Andrea-Bruno/who-invented-llm)).

His experience with large-scale online automation was also documented in 2019 by the Italian television programme *Report*, in a story subsequently covered by [Open](https://www.open.online/2019/10/30/report-andrea-bruno-il-grillino-emigrato-in-russia-che-manovrava-migliaia-di-profili/), at a time when today's AI agent ecosystem had not yet become mainstream.

More recently, his work has extended to contributing to other open-source AI agent frameworks, including [Qwen Code](https://github.com/QwenLM/qwen-code/pull/12461) and [Codewhale](https://github.com/codewhale-hq/Codewhale/pull/6604). In Qwen Code he works on the harness itself — the layer that drives the model — with a focus on making it run efficiently against LLMs served **locally**, on hardware you own, and not only against hosted endpoints. These contributions address practical aspects of agent execution, concurrency control, and decision-making mechanisms, reflecting an ongoing effort to improve the efficiency and controllability of AI systems.

Qwen is not a marginal name in the field: Apple chose Alibaba's Qwen models to power Apple Intelligence in China. Working inside that project's harness is therefore experience gained where the models run in products of international reach — the same ground on which the agent loop of AgentBridge was designed and measured.

He is also the author of a different idea of agentic AI, deterministic instead of generative: a technology that does not write code into files, but works at runtime and takes over a large part of what a developer normally does. That project is [UISupportBlazor](https://github.com/Graphene-Lab/UISupportBlazor), and its underlying engine has been merged into AgentBridge to extend what its agents can do.

The focus of AgentBridge is to develop an AI automation framework that combines the flexibility of large language models with deterministic software components, while embracing a *trustless* philosophy. This approach is consistent with other open-source projects in our repository involving cloud technologies, asymmetric cryptography, post-quantum cryptography, and *non-custodial* cryptocurrency wallets.

The underlying principle is simple: users should not have to place unconditional trust in a developer, a service provider, or a black-box AI system when independent verification is technically possible. Digital sovereignty means retaining meaningful control over software, data, models, and computational resources rather than depending entirely on external platforms.

We apply the same philosophy to AgentBridge by publishing benchmarks intended to be reproducible and open to independent scrutiny. The figures presented in this repository reflect our own measurements, but we encourage everyone to run their own tests, inspect the implementation, and challenge our conclusions. Performance depends on hardware, configuration, and workload, and independent verification is the best way to establish what a system can actually deliver.

After all, everyone will tell you that their product is the best in the world. We believe the code, the evidence, and independently reproducible results should speak for themselves.

**Don't trust our claims blindly. Inspect the code, reproduce the benchmarks, and make up your own mind.**

## Our team

![The LLM agent team behind AgentBridge](media/our_team.png)

Anyone reviewing this project might object that it has no team, and that this
weakens its credibility. That assessment would be wrong: it comes from a bias
inherited from a pattern repeated across millions of repositories, so common that
it has become the de facto standard. Applied to a project whose purpose is to
**replace human work**, that very standard is a contradiction in terms — a project
that promises to replace humans, yet could only be built by a large human
organization, would be denying the feasibility of its own goal, and with it its
own effectiveness.

Assembling a project of this kind with hundreds of contributors would make it
not only unbelievable relative to its purpose, but also fragile: each individual
contribution is a potential source of bugs, whether accidental or deliberate,
and no single contributor can ever hold a complete view of what everyone else is
doing. AgentBridge is instead built the way it preaches — by the small team of
LLM agents pictured above, with minimal human resources — proving that the very
work it automates can indeed be automated.

## FAQ

- **What is AgentBridge?** A self-hosted server that runs AI agents behind a full-screen
  terminal chat and an HTTP API speaking the standard OpenAI protocol — one process, your
  machine, your agents, plus a native MCP connector for standard MCP clients. The OpenAI
  compatibility is protocol-level only: the product *is* a standard OpenAI server to any
  client, but it does not use a standard agent system — the agents run on the proprietary
  harness whose tools are compiled .NET assemblies driven as plugins.
- **Is AgentBridge free?** Yes — fully open-source under the
  [GNU Affero General Public License v3.0](LICENSE.md). The **plugin tools** — the agent's
  action engine — ship under the same **AGPL v3.0** license (each `*Tool` repository), except
  [LegalAssistantTool](https://github.com/Graphene-Lab/LegalAssistantTool), released under the
  Andrea Bruno License 1.4.
- **Which LLMs does it support?** DeepSeek, Z.ai, Gemini, Anthropic and any
  OpenAI-compatible endpoint — plus local models via Ollama, ExLlamaV2 or a local bridge,
  switchable on the fly.
- **Does it work offline?** Yes — with a local model, nothing leaves your machine at all.
- **Do my documents leave my machine?** No. The documents area is a plain local folder the
  agent reads; only the model call leaves the machine, and only when you pick a cloud
  provider. A GDPR-ready anonymization switch strips names and identifiers before any
  external call and restores them in the reply.
- **Is it an MCP server?** Yes. The MCP connector is part of the app (JSON-RPC at
  `http://localhost:5290/mcp`, listed on the Official MCP Registry as
  `io.github.Graphene-Lab/agentbridge`) and it goes further: tools run in-process as
  compiled .NET plugins inside an application-level sandbox, with no separate servers,
  interpreters or HTTP hops between the agent and its actions.
- **Can it give legal advice?** Yes, with a scope that is stated instead of implied. The
  [LegalAssistantTool](https://github.com/Graphene-Lab/LegalAssistantTool) plugin answers Italian civil
  and criminal questions and drafts legal opinions that cite only articles and judgments present in its
  local archive, each with the exact reference and a link to the official source; a citation that cannot
  be verified is removed before the answer is returned, and the output always carries the disclaimer
  that it supports — and does not replace — a lawyer. Other countries can be added on request.
- **What hardware does it need?** From a Raspberry Pi / Rockchip RK3588-class device up to
  a Ryzen AI Max+ 395, NVIDIA GB10 or Jetson — see the
  [hardware section](#agent-bridge-your-ai-assistant-for-office-work).
- **Is the Xiaomi AI Cube supported?** Yes, it is particularly suitable for this device, transforming it into a very powerful standalone agent machine.
- **Do I need to install .NET?** No — every archive is self-contained (~460 MB) and
  already includes the Kokoro TTS voices and model.

---

Built on the [AIOffice](https://github.com/Graphene-Lab/AIOffice) ecosystem ·
[AgentBridge](https://github.com/Graphene-Lab/AgentBridge) repository.
