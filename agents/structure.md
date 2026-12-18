# SPLA Project Structure

This file is an agent-facing map of the current repository layout.

## Solution

The active solution file is `SPLA.slnx`.

Projects live under `src/` grouped by architectural layer, with tests under `tests/`. Each layer
folder carries a directional `AGENTS.md` where it has non-trivial local invariants (`src/core`,
`src/agent`, `src/service`, `src/apps`, `src/plugins`) — read the one for the layer you are editing
in addition to the root `AGENTS.md`.

### `src/core/` — foundation (no upward/outward deps)

- `SPLA.Domain`: Shared domain models and cross-project contracts. Contains ambient-scope utilities that tools use without signature changes: `ProgressScope`/`ProgressTree`/`ProgressNode` (progress tree per agent turn), `ToolHostScope` (current `IToolHost`+`AgentMode`), `ClarifyScope`, `AgentSessionScope`. Also the host boundary (`ISandbox`/`IWorkspace`/`IShell`/`ICapabilityGate`), project backends (`IProjectBackend`/`IBucket`), identity, and secrets.
- `SPLA.Library`: The skill library — holdings, catalog, sources, frontmatter. Depends on `SPLA.Domain` only: it knows nothing of the tool host, and `SPLA.MCP.Core` references it rather than the other way round.
- `SPLA.MCP.Core`: MCP host core, tool abstractions, plugin metadata, plugin loading, permissions (`PermissionManager`, `PermissionScope`), and tool help routing.
- `SPLA.Observability`: Shared logging, tracing, metrics, correlation, and log destination infrastructure.
- `SPLA.Instances.Contracts`: Hosting-independent registry contracts and frame types shared by the hosts and the desktop shell.
- `SPLA.Platform`: Browser and process launching, plus Windows shell integration.
- `SPLA.Secrets.Dpapi`: Windows DPAPI secret backend registered by host entry points.
- `SPLA.Ssh.Core`: SSH connection settings, connection factory, and live terminal sessions.

### `src/agent/` — the agent loop

- `SPLA.Agent`: The single agent loop (`ConversationOrchestrator`), this product's context contributors (`Composition/`, folded by `SPLA.MCP.Core`'s `AgentContextComposer` — see [`composition.md`](composition.md)), mode-based tool gating (`ToolModeFilter`), and headless skill sub-agents (`SpawnedAgentRunner`).
- `SPLA.Runtime`: The autonomous, transport-neutral agent runtime — the embeddable "SPLA Runtime". Owns the full agent stack for one project (`AgentRuntime`: LLM client, tool host, plugins, skills, project KV, prompt, token tallies), per-chat state (`ChatRuntime`), the open-chat set (`ChatRegistry`), the multi-project home (`AgentRuntimeRegistry`), the in-process domain-event hub (`ServiceEvents`), and sidecar image persistence (`ChatImages`). Zero dependencies on any client or protocol: CLI, the WebSocket service, and standalone hosts (see `demo/workers/`) all reference this project and get an identical agent. Wire/DTO projections of these objects live in `SPLA.Service` (`Chat/RuntimeProjections.cs`), never here.
- `SPLA.MCP.BasicTools`: Built-in tools for filesystem, shell, .NET build/test, context, date/time, web fetch, and web search. Reach the system only through `HostServices.Sandbox`.

### `src/llm/`

- `SPLA.LLM.LMStudio`: Local LLM provider integration for LM Studio / OpenAI-compatible API endpoints.
- `SPLA.LLM.LocalAI`: LocalAI provider integration.
- `SPLA.LLM.OpenAiCompat`: Shared OpenAI-compatible client implementation.
- `SPLA.LLM.OpenRouter`: OpenRouter provider integration.

### `src/documents/`

- `SPLA.Documents.Model`: the semantic document model (`ContextDocument` + typed blocks) and its
  renderers (markdown, plain text, JSON), plus the `IDocumentExtractor` contract a document backend
  implements. **Dependency-free and deliberately outside `SPLA.Domain`**: the core reads a payload's
  MIME label and never its contents, so knowledge of headings, list nesting and table shape must not
  live in the foundation. Referenced by document-provider plugins, which each carry their own copy
  inside their load context — safe precisely because no instance of these types ever crosses the
  plugin boundary; bytes plus a content type do. See
  [`ADR_20260824_plugins_document-context`](../docs/adr/ADR_20260824_plugins_document-context.md).

### `src/editor/`

- `SPLA.Editor.Schema`: Schema/JSON editor domain (content sources, schema registry) for the workspace forms/text editors.

### `src/identity/`

- `SPLA.Identity.Windows`: Windows identity provider (`net10.0-windows`) mapping `WindowsIdentity`/`WindowsPrincipal` → `IIdentity`. A platform DLL loaded by reflection, not referenced by the host.

### `src/service/` — service core & wire protocol

- `SPLA.Service`: WebSocket host (`SplaServiceHost`), per-project/per-chat runtimes (`AgentRuntime`/`ChatRuntime`/`AgentRuntimeRegistry`), and the message-handler registry (`Protocol/MessageRouter.cs` + `Protocol/Handlers/*`). `ClientConnection` owns only transport, auth/handshake, correlation, and turn plumbing.
- `SPLA.Service.Contracts`: The wire protocol — `MessageTypes` constants and payload DTOs shared with the web client.
- `SPLA.Mcp`: Lightweight MCP server (`McpStdioServer` over stdio, `McpHttpHandler` for transport-agnostic Streamable HTTP POST/SSE framing, `McpHttpServer` pure-BCL loopback listener on `127.0.0.1:<port>/mcp`) and progress reporting (`SPLA.Domain` + BCL only, no `Microsoft.AspNetCore.App`).
- `SPLA.Mcp.Client`: External MCP sessions, transport implementations, and proxy tools.
- `SPLA.Instances`: Who is running, and where. `FileInstanceRegistry` answers it from the filesystem alone — known projects from `IProjectProvider`, liveness from each project's own `.spla/instance.json`, which the OS releases on any death, so there is no instance directory to prune. `RegistryHub` is the other backend's core — instances register themselves over a channel whose liveness IS the registration, so nothing here checks a pid or prunes a timer; `RemoteInstanceRegistry` reads it back over HTTP and `InstanceRegistrar` is the instance side. Referenced by the CLI (`spla ps`, `spla stop`, `spla hub`) and by the server, because a deployment without `SPLA.Server` is a different scenario rather than a smaller one, and the code has to be the same for both. Carries no hosting dependency of its own: the HTTP/WebSocket routes live in `SPLA.Service` (`Hosting/RegistryEndpoints.cs`, `Hosting/RegistryHubHost.cs`).

### `src/apps/` — entry points

- `SPLA.CLI`: Command-line entry point (REPL + `serve`) on the same core/LLM/tools/observability layers.
- `SPLA.Server`: Domain deployment host — Negotiate auth, per-user file areas, identity provider loaded by config. References no platform.
- `SPLA.UI.Avalonia`: Desktop shell. A WebView over the web client that spawns a child `SPLA.CLI serve` on loopback (`EmbeddedServiceLauncher`) and talks the same protocol a browser does.

### `src/plugins/` — plugins & skills

- `SPLA.Plugins.Network`: Network plugin with host info, LAN scan, port scan, ping, nslookup, HTTP GET/HEAD, port check, and traceroute tools.
- `SPLA.Plugins.Roslyn`: Roslyn C# tooling plugin. `roslyn_compile_check` compiles a self-contained snippet against the .NET BCL and returns diagnostics. `roslyn_script_run` compiles and runs a C# script (top-level statements) that drives a plan by invoking tools via `ctx.Run(name, args)`, with `Task.WhenAll` parallelism and progress reporting. `roslyn_project_build`, `roslyn_project_run`, and `roslyn_project_test` shell out to the real `dotnet` SDK against actual files in the workspace (build a `.csproj`/`.sln`, run a project or a single `.cs` file-based app, run `dotnet test`) — `Scope.Shell`, `Risk.High`; a shared `DotnetCli` runner enforces workspace-path containment, a hard timeout, and process-tree kill. `CopyPlugin` copies the built plugin to `plugins/roslyn/` in the CLI and UI output directories (paths are relative to `src/plugins/` → `src/apps/`).
- `SPLA.Skills.Network`: Network skill definitions (`.md` files). Independent of the plugin — skills are instructions, not code. Built via `Microsoft.Build.NoTargets`; `CopySkills` target copies files to `plugins/network.skills/` in the CLI and UI output directories (paths are relative to `src/plugins/` → `src/apps/`).
- `SPLA.Plugins.OneC`: 1C analysis plugin with indexing, object lookup/explanation, references, dependency analysis, readers/writers, and a UI-neutral typed graph-data layer. Its plugin-owned Vue browser consumes DTOs through `plugin.action`; it never reads SQLite directly. The former `SPLA.Plugins.OneC.Avalonia` project was removed.
- `SPLA.Plugins.Sql`: SQL query/schema/execute plugin. Its settings UI (named connections) ships as an in-plugin web panel; the former `SPLA.Plugins.Sql.Avalonia` editor was removed. The shared `SPLA.Plugins.Host.Avalonia` project was removed with the legacy plugin UI layers.
- `SPLA.Plugins.Documents`: the native document backend (`id: documents`). `document_extract` turns a
  `.docx` into markdown / plain text / a JSON block tree via the Open XML SDK and
  `SPLA.Documents.Model`; `spreadsheet_inspect`, `spreadsheet_read_rows` and `spreadsheet_append_rows`
  read and extend `.xlsx` (ClosedXML) and `.csv`/`.tsv` (native) **by column header**, never by cell
  address, leaving every other cell, format and formula untouched. It also registers three
  `docx → markdown | text | json` pairs into the core `FormatConverterRegistry`, which is what makes
  `resource_read … as: text/markdown` work on a `.docx` address. Only the Context/Data half of
  document work lives here — layout, styles and formulas (Artifact) are a separate class with a
  separate API that does not exist yet.
- `SPLA.Skills.Documents`: Document skills (`.md`). `CopySkills` copies them into
  `plugins/documents/skills/` in the CLI and UI output, which is also the layout `PublishAll.ps1`
  ships — so unlike `SPLA.Skills.Network` there is no dev/publish divergence here, and the skills
  follow the `documents` plugin's single enable switch.
- `SPLA.Plugins.Browser`: Playwright-driven browser automation plugin.
- `SPLA.Plugins.Browser.Screencast`: Embedded headless-browser panel provider. It streams in-memory
  frames through the generic plugin-panel transport and exposes a narrow agent tool set over that
  same shared page; the separate `SPLA.Plugins.Browser` automation engine remains independent.
- `SPLA.Plugins.Ssh`: SSH tools and terminal integration.
- `SPLA.Plugins.Android`: Android device integration.
- `SPLA.Plugins.Geometry`: Image markup and geometry tools.
- `SPLA.Plugins.Pdf`: PDF inspection, text-layer extraction (`PdfPig`), and bounded full-page PNG rasterization (`PDFtoImage` + `SkiaSharp`), plus `application/pdf` format projections for `resource_read`.
- `SPLA.Skills.Geometry`: Geometry skills shipped with the Geometry plugin.
- `SPLA.Plugins.Test`: Test plugin included in `SPLA.slnx`.

### `tests/`

- `SPLA.Tests`: Test project. Protocol tests bind an OS-assigned free port (`FreePort()`), never a hardcoded one.

### `demo/` — examples

- `workers/VisionAgent`: A headless runtime host that opens a normal `.spla` project file
  (`vision.spla`), sends video frames from a USB camera, RTSP stream, or file to the model,
  and prints the analysis. The prompt comes from `agent.instructions`; capture settings live
  in the same file under `vision:`.
- `workers/LogSentry`: A headless console app that tails a log file, batches suspicious lines, sends them to an agent for triage, and prints the verdict.
- `workers/Summarizer`: A standalone runtime host that summarizes input text.
- `projects/RemoteWeb`: An embedded browser-automation demo for remote Web access. Its `.spla` enables only the narrow Screencast tool set needed to open Wikipedia, visibly type a search, click through, and read the result; the ASCII-only `Run.cmd` delegates to `Run.ps1`, which builds that plugin, opens Browser Lab beside the chat, starts `SPLA.CLI serve` on the LAN, and seeds the first Web chat through `--new-chat` with UTF-8-safe argument handling.

## Non-code top-level folders

- `web/`: The Vue 3 + TS + Vite browser client, embedded into `SPLA.Service` at build time. Package
  manager is `npm`, pinned by `web/package-lock.json` — as it is in all six web projects here.
  `PublishAll.ps1`, the `Exec` steps in `SPLA.Service.csproj` / `SPLA.Editor.Schema.csproj`, and both
  CI workflows all drive it through `npm`. pnpm was considered for its cross-worktree deduplication
  and rejected on measurement — see
  [ADR_20260818_build_package-manager](../docs/adr/ADR_20260818_build_package-manager.md), which also
  names the condition for revisiting it.
- `docs/diagrams/`: workspace of the separate SeMaps project (diagram editor and server), opened by
  `spla.semaps` / `ViewArchitecture.cmd` via the installed `semaps` binary
  (https://github.com/KOE73/SeMaps).
- `docs/`, `agents/`, `Images/`: Documentation and assets (unchanged by the layered `src/` layout).
- `.github/workflows/`: GitHub Actions. `ci.yml` (build + tests on `main`/`work` and on pull
  requests into `main`) and `release.yml` (every push to `main` and manual runs). See
  [release.md](release.md).
- `CHANGELOGS/`: Release notes, written by hand. Three working files — `current-log.md` (detailed,
  dated), `current-list.md` (one line per change, derived from the log) and `current-summary.md`
  (prose, rewritten before each push to `work`). The release commit freezes these into
  `v<version>.md` and writes `v<version>-notes.md` for the GitHub release body. Rules in
  [release.md](release.md).

## Root Files

- `AGENTS.md`: Entry-point instructions for agents working in this repository — the core rules and
  an index of everything under `agents/`.
- `CLAUDE.md`: One-line import of `AGENTS.md`, so Claude Code loads the core into every session.
- `README.md`: Main English user README.
- `README.ru.md`: Main Russian user README.
- `spla.spla`: Example/current SPLA project file for this workspace.
- `PackNuGet.ps1`: Packs the embeddable SPLA engine libraries (all `src/**/*.csproj` opting in with `<IsPackable>true</IsPackable>`) into a local NuGet directory feed (defaults to `C:\GitKOE\local\nuget`, overridable via `-OutputDir`) for local `<PackageReference>` development before `NuGet.org` publishing.
- `PublishAll.cmd`: Release packaging script for UI, CLI, plugins, and ZIP output. The underlying
  `PublishAll.ps1` accepts `-VersionBuild`, which `release.yml` passes in so a published ZIP carries
  the version of the tag it was built from; `PublishAll.cmd` passes nothing, so a local run keeps
  the committed defaults.
- `Directory.Build.props`: Shared MSBuild properties, including the version parts (`VersionMajor`/`VersionMinor` by hand, `VersionBuild` from CI, optional `VersionSuffix` for prerelease NuGet packs) and packaging defaults (`IsPackable=false` by default; shared NuGet metadata inherited by opt-in packable libraries).
- `SPLA.slnx`: Solution file with project entries and solution folders for README, user docs, and agent docs.

## Documentation Layout

- `agents/`: Agent-facing documentation and implementation rules. Files here are written in English.
- `docs/`: User-facing README-style documentation. English files use `readme_*.md`; Russian files use `readme_*_ru.md`.

See `agents/documentation.md` for the exact documentation and translation rules.

Current user docs:

- `../docs/ideas/IDEA_20260611_core_todo-general.md`: User-maintained TODO notes. Agents should not treat this file as agent instructions.
- `docs/embedding/`: Dedicated embedding guide suite (`README.md`/`README.ru.md`, `readme_tiers`, `readme_scenarios`, `readme_prompts_and_api`) for external hosts and coding agents.
- `docs/readme_security_ru.md`: Russian user-facing security/modes documentation.

Current agent docs:

- `agents/avalonia.md`: Avalonia UI development rules.
- `agents/chat-feed.md`: Chat feed events and subscriber lifecycle.
- `agents/composition.md`: Agent context contributors and system prompt composition.
- `agents/csharp.md`: Modern C# language usage and naming rules.
- `agents/documentation.md`: Documentation layout, parallel-branch doc rules, and translation rules.
- `agents/git.md`: Branches, worktrees, commit permission, commit message types.
- `agents/glossary.md`: Russian terminology for SPLA documents.
- `agents/release.md`: CI, releases, and the changelog.
- `agents/observability.md`: Observability conventions.
- `agents/plugins.md`: Plugin system and tool naming conventions.
- `agents/protocol.md`: Wire protocol & event registry (every `MessageTypes` constant; guarded by `ProtocolDocTests`).
- `agents/secrets.md`: Secret storage, scopes and credential references.
- `agents/security.md`: Agent permission modes and capabilities.
- `agents/skills.md`: Skill system architecture (lifecycle, assembly order, permission matrix).
- `agents/spla-file.md`: `.spla` project file format.
- `agents/structure.md`: This repository structure map.
- `agents/sys_prompt_rules.md`: System-prompt authoring rules (avoiding rule contradictions).
- `agents/tool-args.md`: Tool argument conventions.
- `agents/toolsets.md`: Tool set levels and per-chat activation.
- `agents/ui-theming.md`: UI theming and density rules.
- `agents/data-ownership.md`: Data ownership rules — UI must not own domain data. Read before adding any registry, flag, or discovery logic.

Per-layer directional docs also live next to the code: `src/core/AGENTS.md`, `src/agent/AGENTS.md`,
`src/service/AGENTS.md`, `src/apps/AGENTS.md`, `src/plugins/AGENTS.md`, `web/AGENTS.md`.

## Skills

Skills are named instruction sets. Project skills come from the sources configured in `spla.spla`,
and packaged plugin skills ship alongside their corresponding plugins.

- `skills/`: Project skill source for examples and procedures shared with the repository.
- `src/plugins/SPLA.Skills.Documents/`: Document skills — `documents.docx-to-registry`
  (read a document, record it as a spreadsheet row). Copied into `plugins/documents/skills/`.
- `src/plugins/SPLA.Skills.Geometry/`: Image markup skills shipped in `plugins/geometry/skills/`.
- `src/plugins/SPLA.Skills.Network/`: Network skills. Built by `SPLA.Skills.Network.csproj` (Microsoft.Build.NoTargets).
  - **Debug builds:** the `CopySkills` target copies `meta.yaml` + `skills/*.md` into a flat
    `plugins/network.skills/` folder in the CLI and UI output. Because that folder carries its own
    `type: skills` `meta.yaml`, `PluginManager` registers the skills from it directly (via
    `RegisterFromPlugin`).
  - **Publish builds:** `PublishAll.cmd` instead `xcopy`s `src\plugins\SPLA.Skills.Network\skills` into
    `plugins\network\skills\` (a `skills` subfolder of the network DLL plugin), where the legacy
    `SkillManager.LoadSkills` scan path (`plugins/*/skills/*.md`) picks them up.
  - Net effect is the same skill set either way; the two layouts + two discovery mechanisms are a
    known fragility, not a bug.

**Skill file format:**
```markdown
---
id: plugin.skill-name
description: One-line description used as the skill index entry in the system prompt.
---

# Skill Title

## Tool availability
[standard preamble — prefer lower_snake_case network tools, fall back to shell when allowed]

[skill instructions...]
```

**Runtime behavior:**
- `SkillLibrary` (in `SPLA.Library`) scans `plugins/*/skills/*.md` on startup and builds its holdings.
- `CapabilityRegistry` includes skills alongside tools and plugins in a unified list.
- `SidebarPanelViewModel` displays skills from `CapabilityRegistry` — it does NOT scan files or own skill data.
- System prompt receives only the skill index (`id — description`, one line per skill).
- Model calls `skill_activate {"id": "<skill-id>"}` to get full skill instructions when a request matches.
- The `IsEnabled` flag persists via the `skills:` section in `.spla` / `defaults.yaml`.

**Slash commands:** `/skills` lists all skills; `/skills load <id>` injects skill body into the current chat context.

## Plugins

Plugin projects use `meta.yaml` manifests and are published into `.publish/work/plugins/<plugin-id>/` by `PublishAll.cmd`.

Current plugin manifests:

- `src/plugins/SPLA.Plugins.Network/meta.yaml`: `id: network`, `type: dll`.
- `src/plugins/SPLA.Plugins.Roslyn/meta.yaml`: `id: roslyn`, `type: dll`.
- `src/plugins/SPLA.Plugins.OneC/meta.yaml`: `id: onec`, `type: dll`.
- `src/plugins/SPLA.Plugins.Sql/meta.yaml`: `id: sql`, `type: dll`. (The former `sql_avalonia` settings-editor plugin was removed; its connection editor now lives in the plugin's web settings panel.)
- `src/plugins/SPLA.Plugins.Documents/meta.yaml`: `id: documents`, `type: dll`.
- `src/plugins/SPLA.Plugins.Pdf/meta.yaml`: `id: pdf`, `type: dll`.
- `src/plugins/SPLA.Plugins.Browser/meta.yaml`: `id: browser`, `type: dll`.
- `src/plugins/SPLA.Plugins.Browser.Screencast/meta.yaml`: `id: browser_screencast`, `type: dll`.
- `src/plugins/SPLA.Plugins.Ssh/meta.yaml`: `id: ssh`, `type: dll`.
- `src/plugins/SPLA.Plugins.Android/meta.yaml`: `id: android`, `type: dll`.
- `src/plugins/SPLA.Plugins.Geometry/meta.yaml`: `id: geometry`, `type: dll`.
- `src/plugins/SPLA.Plugins.Test/meta.yaml`: Test plugin manifest.

## Publish Output

Generated output is not source:

- `.publish/work/`: Ready-to-run application folder.
- `.publish/work/plugins/`: Published plugin folders.
- `.publish/work/branch.txt`: The git branch `PublishAll.ps1` was run from (blank/absent for a
  build off `main`). `SystemOps.GetBuildBranch()` reads it next to the exe and puts it on
  `WelcomePayload.Branch`; the web client (`ProjectBar.vue`) shows a red/yellow banner whenever it
  is set, so a non-main build in daily use cannot be mistaken for main.
- `.publish/zip/SPLA.zip`: ZIP package created by `PublishAll.cmd`.

Do not treat `.publish/` contents as authoritative source.

**File association follows the last build.** `PublishAll.ps1` always ends by running
`.publish\work\SPLA.CLI.exe system register-association` (`SystemCommands.cs` in `SPLA.CLI`,
wrapping `SystemOps.RegisterFileAssociation` in `SPLA.Service`) — the `.spla` extension in Explorer
is re-pointed at whichever build was published most recently, deliberately, even across worktrees.
Publishing from a different worktree silently changes what double-clicking a `.spla` file opens.
