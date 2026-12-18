# Prompt Auto-Generation & C# Integration Rules

Russian version — [`readme_prompts_and_api_ru.md`](readme_prompts_and_api_ru.md).

This reference explains what SPLA injects into the model prompt automatically, what the embedding host/agent must write itself, and which runtime pitfalls to avoid in headless or cross-platform integrations.

---

## 1. What SPLA Generates Automatically vs What You Write

When using `AgentRuntime` or `AgentContextComposer` with [`AgentContributors.Default`](../../src/agent/SPLA.Agent/Composition/AgentContributors.cs), the system prompt is assembled top-to-bottom in strict authority order:

| Slot | Contributor | Generated Automatically? | What It Contains |
|---|---|---|---|
| 1 | `ModeContributor` | Yes | Preamble for `Chat` / `Research` / `Inspect` / `Edit` / `Agent` |
| 2 | `CoreFeatureContributor` | Yes *(per enabled `core.*`)* | Prompts for enabled capabilities (`core.workspace`, `core.discipline`, `core.memory`, `core.blobs`, …) |
| 3 | `MountsContributor` | Yes *(when `mounts:` set)* | External read/write folder mount table |
| 4 | **`InstructionsContributor`** | **Host `.spla` input** | Markdown files listed in `agent.instructions` — **put your task contract here** |
| 5 | `ProjectAgentsContributor` | Yes *(when `agents_md: inject`)* | `<AGENTS.md>` of the workspace (**set `agents_md: ignore` in embedded workers!**) |
| 6 | **`CustomPromptContributor`** | **Host `.spla` / code input** | Inline `agent.custom_prompt` override or role prompt tail |
| 7 | `SkillsContributor` | Yes *(when `core.skills` on)* | On-demand skill index and active skill body |
| 8 | `ToolSetsContributor` | Yes *(unless `Chat` mode)* | 1-line announcements for `agent_demand` tool sets |
| 9 | **`PluginPromptContributor`** | **Yes *(from enabled plugins, unless `Chat`)*** | `default_prompt` from each enabled plugin (`pdf`, `documents`, `sql`, …) |
| 10 | `PluginCommandContributor` | Yes *(unless `Chat` mode)* | Interactive `plugin_run_command` list |
| 11 | **`ResourceSchemesContributor`** | **Yes *(when `core.resources` on)*** | Enabled `scheme://` table (`attachment://`, `file://`, verbs) + `resource_read as=` projections (`application/pdf -> text/markdown \| image/png`) |
| 12 | `WorkingMemoryContributor` | Yes *(when `core.memory` on)* | Turn-message snapshot of `context:*` KV entries |
| 13 | `ScopedAgentsContributor` | Yes *(when `agents_md: inject`)* | Folder-scoped `<agents>` blocks touched during the session |

### Practical Consequence

You **do not** need to document `resource_read`, `attachment://`, `pdf_inspect`, `pdf_extract_text`, `pdf_render_pages`, `document_extract`, or `spreadsheet_*` in your task prompt (`instructions` or `custom_prompt`). Whenever those capabilities/plugins are enabled in `.spla`, SPLA auto-generates their contracts, schemes, projections, and JSON schemas deterministically.

---

## 2. Five Rules When Writing Embedded Prompts & Custom Tools

Derived directly from [`agents/sys_prompt_rules.md`](../../agents/sys_prompt_rules.md):

1. **Write all prompts and custom tool metadata in English.**
   System prompts, `meta.yaml` descriptions, custom `IMcpTool` descriptions/schemas/`Details`, and skill headers must be English. If the task output must be Russian (e.g., Russian document types in `S1`), state that requirement in English (*"Output the Russian document type..."*).
2. **Never duplicate or re-instruct built-in/plugin tools (`One rule, one location`).**
   Repeating *"first call pdf_inspect, then call pdf_render_pages"* in `prompt.md` creates competing authority with plugin prompts and fails Rule 4 / Rule 9 when a tool evolves. State the **domain goal and output format**, not tool choreography.
3. **Always isolate embedded workers with `agent.agents_md: ignore`.**
   Otherwise, if your host process's current/project directory happens to contain a repository `AGENTS.md`, SPLA will inject unrelated developer instructions into your worker's prompt.
4. **Always close fallback ambiguity on weak local models.**
   For deterministic structured output, specify explicit fallback values (`null`, `"unknown"`, omit optional parts) and anti-hallucination constraints (*"if not clearly readable, output null rather than guessing"*).
5. **Follow the SPLA tool Doctrine for custom C# `IMcpTool`s.**
   Narrow typed arguments (enums/primitives instead of freeform scripts), bounded digest responses instead of dumping megabytes into chat history, bulk payloads stored via `DataChannel` / `blob:<handle>`, and honest `ToolScope` / `ToolEffect` / `ToolRisk`.

---

## 3. C# Runtime Checklist for Headless / Embedded Hosts

1. **Secrets before config:** Call `SPLA.Secrets.Dpapi.DpapiSecrets.Register();` (on Windows) *before* `ConfigLoader.LoadAndResolve(...)` so `secret:...` endpoint API keys resolve cleanly.
2. **Permissions without UI prompts:**
   - Put explicit `permissions:` in the `.spla` (`read: allow`, `write: deny/allow`, `shell: deny`, `internet: deny`).
   - Still pass a deterministic `permissionHandler` in `SendAsync(...)` — either `Deny` (to hard-block anything `permissions:` did not already `allow`) or scoped auto-`Allow` for trusted read tools.
3. **Never leave `core.clarify` on in unattended jobs:**
   Omit `core.clarify` from `agent.capabilities` and pass `_ => Task.FromResult<string?>(null)` for `clarifyHandler`, so a model never stalls waiting for human input.
4. **Inline vs Reference attachments (`IncomingFileAttachment`):**
   - Use `FileAttachmentMode.Reference` for binaries (`.pdf`, `.docx`, `.xlsx`) and large files: SPLA stores bytes immediately under `attachment://chat/<name>` and delivers `<attachment name="..." uri="attachment://chat/..." type="..." size="..." mode="reference" />`.
   - Use `FileAttachmentMode.Inline` only for short UTF-8/UTF-16/Windows-1251 text snippets (`.csv`, `.xml`, `.rdl`, `.txt`, `.json`) when you want them directly inside the user message without an extra tool round-trip.
   - Use `ImageAttachment` (`data:image/jpeg;base64,...` or `data:image/png;base64,...`) with explicit `Label` whenever the input is already a picture (camera frame, `.jpg`/`.png` scan).
5. **Reading results from `ChatFeed`:**
   Always subscribe to `chat.Feed` *before* calling `await chat.SendAsync(...)` and unsubscribe via `using var sub = ...` afterwards (`ChatAssistantMessage` carries the final assembled `Message.Content`; `ChatLlmTurn` reports `PromptTokens` and `CompletionTokens`; `ChatDelta` streams tokens live).
6. **Preventing context bloat across batches:**
   Either open a fresh chat per file/item (`chats.CreateNew(...)` — and use `MemoryProjectBackend` if you do not want chat JSON files accumulated on disk) or call `chat.Rewind(userMsgId, before: true)` as shown in [`VisionAgent/Program.cs`](../../demo/workers/VisionAgent/Program.cs). Pair this with `agent.tool_images: last` when tools render images (like `pdf_render_pages`).
7. **Taming reasoning latency (`llm.reasoning_level`):**
   Thinking models (`Gemma`, `Qwen`, `gpt-oss`) can spend 5–10x more time thinking than answering on simple frame/scan classification. Set `llm.reasoning_level: off` (Tier 0/1) or `low` (Tier 2) in the worker `.spla`.
