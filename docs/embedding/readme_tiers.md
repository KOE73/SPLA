# Configuration Tiers (From Bare Base to Max-Max)

Russian version — [`readme_tiers_ru.md`](readme_tiers_ru.md).

One of SPLA's core principles ([`Doctrine.en.md`](../Doctrine.en.md)) is **never paying context-window tokens for tools the model does not need**. Every unnecessary tool schema or prompt block measurably degrades local 4B–32B models. Pick the lowest tier that covers your scenario.

---

## Tier Matrix Overview

| Tier | Name | `agent.mode` | `agent.capabilities` | `plugins` | `agents_md` | Context Overhead | Typical Use Cases |
|---|---|---|---|---|---|---|---|
| **Tier 0** | **Bare Text LLM** | `Chat` | `[]` *(none)* | `"*": false` | `ignore` | Minimal (mode + task prompt only) | Log triage, classification, structured text summarization, prompt benchmarks (`LogSentry`, `Summarizer`) |
| **Tier 1** | **Pure Vision Turn** | `Chat` | `[]` *(none)* | `"*": false` | `ignore` | Minimal (`ImageAttachment` frame(s) only) | Live camera / frame analysis, JPG/PNG scan naming when input is already a raster image (`VisionAgent`, Transport recognition) |
| **Tier 2** | **Read-Only File & Scan Reader** | `Research` | `[core.discipline, core.resources, core.blobs]` *(optionally `resources.file: false`)* | `"*": false`, plus `pdf` / `documents` | `ignore` | Low (`resource_*` + `pdf_*` / `document_*`) | Mixed JPG + PDF post-scan auto-renamer, `.docx`/`.xlsx`/`.csv`/`.pdf` extraction without host disk access |
| **Tier 3** | **Structured Intake & Controlled Write** | `Edit` | `[core.discipline, core.resources, core.memory, core.blobs]` *(optionally `core.files`)* | `"*": false`, plus `pdf`, `documents` | `ignore` | Medium | Extracting fields from invoices/acts and appending rows to `.xlsx`/`.csv` registers |
| **Tier 4** | **Embedded App Copilot** | `Inspect` or `Edit` | `[core.workspace, core.discipline, core.resources, core.memory, core.skills, core.toolsets, core.clarify, core.blobs]` | Selected plugins with `toolsets: agent_demand` / `skill_demand` + **host C# `IMcpTool`s** | `ignore` or `inject` | Medium (grows on demand) | Domain UI assistants (e.g. MAUI / desktop app over NuGet) and single-domain DB/1C/SSH helpers |
| **Tier 5** | **Max-Max Autonomous Workspace** | `Agent` | *omitted* *(all 16 `core.*` enabled)* | Enabled as needed (`roslyn`, `ssh`, `browser`, `sql`, `documents`, `pdf`, …) | `inject` | High (16k–128k+ windows recommended) | Autonomous coding, multi-role agent teams (`roles` + `agent_correspond`), shell + sub-agents |

---

## Copy-Paste `.spla` Templates by Tier

### Tier 0 — Bare Text LLM (Zero Tools)

```yaml
version: 1
name: Text Worker

agent:
  mode: Chat
  agents_md: ignore
  capabilities: []
  instructions:
    - prompt.md

plugins:
  "*":
    enabled: false

llm:
  provider: lmstudio
  endpoint: http://127.0.0.1:1234/v1
  model: auto
  temperature: 0.2
  reasoning_level: off
```

> Why `capabilities: []` instead of omitting it? When `agent.capabilities` is **omitted**, SPLA enables **all 16** built-in capabilities (`core.*`). Even in `Chat` mode, leaving `agent.capabilities` unset exposes `Agent`-scoped tools (`agent_memory_*`, `skill_*`, `toolset_*`, `context_checkpoint_*`, `image_view`). Writing `capabilities: []` makes the tool list strictly empty (`tools: []`).

---

### Tier 1 — Pure Vision Turn (Zero Tools + Images)

```yaml
version: 1
name: Vision Worker

agent:
  mode: Chat
  agents_md: ignore
  capabilities: []
  tool_images: last
  instructions:
    - prompt.md

plugins:
  "*":
    enabled: false

llm:
  provider: lmstudio
  endpoint: http://127.0.0.1:1234/v1
  model: auto
  temperature: 0.1
  reasoning_level: off

permissions:
  read: deny
  write: deny
  shell: deny
  internet: deny
```

- Pass frames as `images: [new ImageAttachment(dataUrl, "frame.jpg")]`.
- Reuse one chat with `chat.Rewind(msgId, before: true)` or create a fresh chat per image so prior images do not exhaust a small model's context window.

---

### Tier 2 — Read-Only File & Scan Reader (`attachment://` + PDF / Documents)

Use this tier whenever inputs arrive as **arbitrary files** (`.pdf` digital or scanned, `.docx`, `.xlsx`, `.csv`, `.rdl`, images):

```yaml
version: 1
name: Document & Scan Reader

agent:
  mode: Research
  agents_md: ignore
  tool_images: last
  capabilities:
    - core.discipline
    - core.resources
    - core.blobs
  instructions:
    - prompt.md

resources:
  file: false         # optional fence: allow attachment:// only, hide workspace/host file://

plugins:
  "*":
    enabled: false
  pdf:
    enabled: true     # pdf_inspect, pdf_extract_text, pdf_render_pages + application/pdf -> text/image
  documents:
    enabled: false    # enable if .docx / .xlsx / .csv are also processed

permissions:
  read: allow         # unattended headless read of attached resources without interactive prompts
  write: deny
  shell: deny
  internet: deny

llm:
  provider: lmstudio
  endpoint: http://127.0.0.1:1234/v1
  model: auto
  temperature: 0.1
  reasoning_level: low
```

Notes:
- Why `mode: Research` (not `Chat`)? `Chat` mode filters out `Scope.Project` read tools (`resource_read`, `pdf_*`, `document_*`). `Research` allows all `Read` tools while blocking file writes, shell execution, and network mutations.
- Keep `resources.file: false` if your worker receives all inputs via `IncomingFileAttachment` (`attachment://chat/...`) and must never scan arbitrary workspace paths.

---

### Tier 3 — Structured Intake & Controlled Write

Use this tier when the agent reads incoming documents/PDFs and appends extracted records into a local `.xlsx`/`.csv` registry or writes an attachment output:

```yaml
version: 1
name: Registry Intake Worker

agent:
  mode: Edit
  agents_md: ignore
  tool_images: last
  capabilities:
    - core.discipline
    - core.resources
    - core.memory
    - core.blobs
  instructions:
    - prompt.md

plugins:
  "*":
    enabled: false
  pdf:
    enabled: true
  documents:
    enabled: true

permissions:
  read: allow
  write: allow
  shell: deny
  internet: deny
```

---

### Tier 4 — Embedded App Copilot (Host C# Tools + On-Demand Tool Sets)

Use this tier when embedding SPLA into an interactive application where the user can chat, clarify ambiguities, and trigger domain tools (either custom C# `IMcpTool` implementations registered by the host or levelled SPLA plugins):

```yaml
version: 1
name: Embedded App Copilot

agent:
  mode: Inspect          # or Edit when the copilot mutates project state directly
  agents_md: ignore
  capabilities:
    - core.workspace
    - core.discipline
    - core.resources
    - core.memory
    - core.skills
    - core.toolsets
    - core.clarify
    - core.blobs

toolsets:
  sql: agent_demand      # 1-line announcement until toolset_activate
  documents: enabled     # always disclosed

plugins:
  "*":
    enabled: false
  documents:
    enabled: true
  sql:
    enabled: true
```

---

### Tier 5 — Max-Max Autonomous Multi-Role Workspace

```yaml
version: 1
name: Autonomous Workspace

agent:
  mode: Agent
  agents_md: inject
  # capabilities omitted -> all 16 core.* capabilities enabled

roles:
  - researcher
  - coder

permissions:
  read: allow
  write: allow
  shell: ask
  internet: allow
```

---

## Reference: Built-in `core.*` Capabilities

From [`AgentFeatureCatalog.Order`](../../src/core/SPLA.MCP.Core/Agent/AgentFeatureCatalog.cs):

| Capability ID | Purpose & Exposed Tools | Auto-Enables / Notes |
|---|---|---|
| `core.workspace` | Project/workspace context & clock: `get_context`, `get_current_date_time` | Minimal orientation; omit in stateless frame/scan workers |
| `core.discipline` | Ground rules against hallucinated tool calls and turn stalls *(prompt-only)* | Recommended for Tier 2+ |
| `core.files` | Direct disk filesystem tools: `fs_list`, `fs_read`, `fs_search_text`, `fs_find_files`, `fs_create`, `fs_patch`, `fs_write`, `fs_delete`, `image_view` | Omit when restricting a worker strictly to `attachment://` (`core.resources`) |
| `core.resources` | Unified URI access: `resource_read`, `resource_exists`, `resource_list`, `resource_write`, `resource_delete`, `resource_mkdir` + format projections (`as`) | Required for reading `FileAttachmentMode.Reference` (`attachment://`) |
| `core.shell` | Shell execution: `system_run_shell`, `system_resume_shell`, `system_kill_shell` | Requires `Edit`/`Agent` + shell permission; avoid in untrusted embedded workers |
| `core.web` | HTTP fetch: `web_fetch` (with `trusted_domains`) | — |
| `core.memory` | Two-scope KV store (`session` / `project`): `agent_memory_set/get/delete/list/clear` | Useful in multi-turn jobs |
| `core.checkpoints` | Conversation marks/rollback: `context_checkpoint_set/restore`, `mark_set/rollback` | Automatically implies `core.memory` |
| `core.skills` | Skill catalog & on-demand procedures: `skill_activate`, `skill_deactivate`, `skill_read_resource`, `skill_find` | — |
| `core.toolsets` | Dynamic disclosure: `toolset_activate`, `toolset_deactivate` | Needed when `toolsets.*` uses `agent_demand` |
| `core.spawn` | One-shot parallel sub-agents: `agent_spawn`, `agent_spawn_batch` | Automatically implies `core.roles` (`role_list`) |
| `core.correspond` | Inter-chat correspondence: `agent_correspond`, `agent_introduce`, virtual `reply_*` | Automatically implies `core.roles` (`role_list`) |
| `core.clarify` | Ask user & pause turn: `agent_clarify` | **Keep OFF in unattended batch workers** |
| `core.blobs` | Large-payload inspection: `blob_peek`, `blob_grep` | Useful when `resource_read` / `pdf_render_pages` returns `blob:` handles |
| `core.background_tasks` | Detached tool calls (`background: true`): `task_list`, `task_output`, `task_cancel` | Only needed for long-running Tier 4/5 workflows |
| *(implied)* `core.roles` | Role directory (`role_list`) | Cannot be enabled standalone; automatically enabled by `core.spawn` / `core.correspond` |

## Reference: Built-in Plugins (`src/plugins/`)

| Plugin ID | Tools / Capabilities | When to Enable |
|---|---|---|
| `pdf` | `pdf_inspect`, `pdf_extract_text`, `pdf_render_pages` + `application/pdf` → `text/markdown`, `text/plain`, `application/json`, `image/png` | Reading digital or scanned PDFs |
| `documents` | `document_extract`, `spreadsheet_inspect`, `spreadsheet_read_rows`, `spreadsheet_append_rows` + `.docx` converters | Reading `.docx` or inspecting/appending `.xlsx`/`.csv`/`.tsv` |
| `sql` | `sql_connections`, `sql_test_connection`, `sql_schema`, `sql_query`, `sql_query_plan`, `sql_execute`, `sql_verify_context` | Database inspection / reporting workers |
| `ssh` | `ssh_list_hosts`, `ssh_run`, `ssh_sessions`, `ssh_session_exec/wait/send/close` | Remote server automation |
| `network` | LAN/DNS/HTTP/TLS/port probes (`network_*`) | Infrastructure diagnostics |
| `roslyn` | `roslyn_compile_check`, `roslyn_script_run`, `roslyn_project_build/run/test` | C# compilation / .NET build agents |
| `browser` | Playwright browser automation (`browser_*`) | Web UI automation |
| `browser_screencast` | Embedded Chromium screencast panel (`browser_screencast_info`) | Interactive Web UI inspection |
| `android` | ADB & scrcpy device control (`android_*`) | Android device QA/automation |
| `geometry` | Image markup, grid/coordinate overlay & probe tools (`geometry_*`) | Spatial visual inspection with ruler/probes |
| `onec` | 1C metadata indexer, reference/dependency graph (`onec_*`) | 1C configuration analysis |
