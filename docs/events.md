# Events — let other programs react to what the agent does

Every tool that creates, changes or deletes a file tells AgentBridge what it did. AgentBridge
does nothing with that by itself: you decide, in the configuration, which program or script to
run. That is how a finished podcast becomes a video on YouTube, how a saved workbook is copied
to a network folder, or how a deleted document is logged — without the assistant knowing
anything about those programs.

## Turn it on

The configuration lives in `PersistentData\appsettings.json` (next to the executable; on Linux
and macOS under the OS application-data folder). Add a `FileEvents` section:

```json
"FileEvents": {
  "Enabled": true,
  "Handlers": [
    {
      "Name": "podcast-to-youtube",
      "Tool": "PodcastTool",
      "Changes": [ "Created" ],
      "PathPattern": "*.mp3",
      "Command": "D:\\PodcastPublisher\\PodcastPublisher.exe",
      "Arguments": "--file \"{path}\" --tool \"{tool}\" --action \"{action}\""
    }
  ]
}
```

Restart AgentBridge. Each event that matches a handler launches its command; a handler that
does not match is skipped without a word.

## The fields of a handler

| Field | Meaning |
|---|---|
| `Name` | A label you choose. It appears in the log, so you can tell handlers apart. |
| `Tool` | The tool the event must come from, e.g. `PodcastTool`. Empty or `*` accepts every tool. |
| `Changes` | The kinds of change accepted: `Created`, `Modified`, `Deleted`, `Renamed`, `Moved`, `Copied`. Empty accepts all of them. |
| `PathPattern` | A file-name filter with `*` and `?`, e.g. `*.mp3`. Empty accepts every file. |
| `Command` | The program to run. `.ps1`, `.bat`, `.cmd`, `.sh` and `.py` files are run through their interpreter; anything else is started directly. |
| `Arguments` | The command line, with the placeholders below. Empty passes the standard three: `--tool`, `--action`, `--path`. |
| `WorkingDirectory` | Optional folder to start the command in. |
| `WaitForExit` | `true` makes the agent wait for the command to finish. Default `false`: the tool returns immediately and the command runs on its own. |
| `TimeoutSeconds` | How long `WaitForExit` waits before giving up (default 600). |

## The placeholders

Everything the tool knows about the event is available in `Arguments`:

| Placeholder | Value |
|---|---|
| `{tool}` | The tool that made the change, e.g. `PodcastTool`. |
| `{action}` | `Created`, `Modified`, `Deleted`, `Renamed`, `Moved` or `Copied`. |
| `{path}` | The full path of the file on this machine — the one your program must open. |
| `{agentPath}` | The same file as the agent sees it, e.g. `/podcast/my-show/episode.mp3`. |
| `{name}` | The file name alone. |
| `{targetPath}` | The destination, for rename, move and copy. |
| `{size}` | Size in bytes after the change. |
| `{time}` | When it happened, ISO 8601 with the time zone, e.g. `2026-12-09T04:12:00+01:00`. |
| `{details}` | A short note from the tool (episode topic, document title), when it has one. |

Quote a placeholder that can contain spaces: `--file "{path}"`.

## What you can build with it

- **Publish what the agent produces.** A podcast episode becomes an MP4 with a cover and goes
  to YouTube and Facebook: the handler above launches a small program that does exactly that.
- **Keep a copy elsewhere.** A handler with `PathPattern: "*.xlsx"` and a one-line PowerShell
  script copies every saved workbook to a shared folder.
- **Keep an audit trail.** `Tool: ""`, `Changes: ["Deleted"]` and a script that appends
  `{time} {tool} {path}` to a text file records every deletion.

## What to expect

- The event is raised **after** the file is on disk, so the command always sees the finished
  file.
- The command runs **hidden** and its output goes to the AgentBridge log (`logs\` next to the
  executable), prefixed with the handler name. Nothing is printed over the chat screen.
- A handler that fails, is missing or hangs never affects the agent: the file operation has
  already succeeded and the tool has already returned.
- Events are not a security boundary: a handler runs with your user rights, so only configure
  programs you trust, and keep secrets in the program's own configuration, not in the
  command line.
