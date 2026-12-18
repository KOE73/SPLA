# Practical Embedding Scenarios (Extensible Catalog)

Russian version — [`readme_scenarios_ru.md`](readme_scenarios_ru.md).

This catalog maps real-world embedded workloads to the exact SPLA tier, `agent.mode`, `agent.capabilities`, plugins, and context strategy. **Append new rows to the master matrix as new embedded projects emerge.**

---

## Master Scenario Matrix (Extensible)

| ID | Scenario | Input | Expected Output | Tier | `agent.mode` | `agent.capabilities` | Plugins / Host Tools | Context & Reasoning Strategy |
|---|---|---|---|---|---|---|---|---|
| **S1** | **Post-Scan Document Auto-Renamer (JPG + digital/scanned PDF)** | `.jpg`/`.png` page image or `.pdf` attachment | Normalized filename stem (`YYYY.MM.DD HH:mm <doc type> [No. <num>] [dated <date>]`) or strict JSON | Tier 1 (JPG) / Tier 2 (PDF) | `Research` *(universal)* or `Chat` *(images only)* | `[core.discipline, core.resources, core.blobs]` *(add `resources.file: false`)* | `pdf` plugin (`pdf_*` + `resource_read` text/PNG projections) | Fresh chat per file (or `Rewind`), `tool_images: last`, `reasoning_level: off` / `low`, `temperature: 0.1` |
| **S2** | **Vehicle, Cargo Load & License-Plate Vision Recognizer** | Live RTSP / USB camera frame or photo (`ImageAttachment`) | Timestamped structured vehicle verdict: vehicle type, load state, plate number/readability | Tier 1 | `Chat` | `[]` *(zero tools)* | None (`"*": false`) | `keep_history: 0` (`chat.Rewind` per frame), `tool_images: last`, `reasoning_level: off`, `temperature: 0.1` |
| **S3** | **Log & Telemetry Anomaly Triage** | Batch of new log lines as plain user text | Short anomaly verdict (`OK` / incidents) | Tier 0 | `Chat` | `[]` | None (`"*": false`) | Periodic `chat.Rewind` after window threshold (`demo/workers/LogSentry`) |
| **S4** | **Multi-Model Prompt Evaluation Matrix** | One source document + folder of prompt variants | Output markdown/text per `(prompt, model)` pair + latency/token stats | Tier 0 | `Chat` | `[]` | None (`"*": false`) | Fresh chat per `(prompt, model)` cell (`demo/workers/Summarizer`) |
| **S5** | **Primary Document → Excel/CSV Registry Appender** | `.pdf` scan/text or `.docx` attached file + target `.xlsx`/`.csv` | Extracted fields appended as row(s) keyed by column header | Tier 3 | `Edit` | `[core.discipline, core.resources, core.memory, core.blobs]` | `pdf`, `documents` | `tool_images: last`, fresh chat per batch/document |
| **S6** | **Embedded App / UI Designer Copilot (NuGet Engine)** | User prompt + host application state | Direct host state inspection/mutations via typed host tools | Tier 4 | `Inspect` / `Edit` | `[core.workspace, core.discipline, core.resources, core.memory, core.skills, core.toolsets, core.blobs]` | Host C# `IMcpTool`s registered in `McpHost` | Cross-platform NuGet engine ([`PackNuGet.ps1`](../../PackNuGet.ps1)), `agent_demand` on heavy sets |
| **S7** | **Autonomous Multi-Role Workspace** | Complex repository / DB / infra task | Code patches, tests, diagnostics, cross-chat review | Tier 5 | `Agent` | *omitted* *(all 16 `core.*`)* | `roslyn`, `sql`, `ssh`, `browser`, `documents`, `pdf` | `agents_md: inject`, `roles: [...]`, `toolsets: agent_demand` / `skill_demand` |
<!-- Template for new rows:
| **S8** | **Scenario name** | Input payload | Output format | Tier N | Mode | Capabilities list | Plugins / host tools | Context & reasoning notes |
-->

---

## Scenario Blueprints

### S1 — Post-Scan Document Auto-Renamer (JPG + Digital & Scanned PDF)

**Problem:** A scanner or inbox drop delivers either raster images (`.jpg`, `.png`) or `.pdf` files (sometimes with an embedded digital text layer, often pure camera/flatbed scans with no text layer). The host wants a canonical filename prefix + document identity such as:

`2026.12.18 14:05 ТОРГ-12 №148 от 15.12.2026`

#### Why Two Input Paths Work Together Cleanly

1. **Images (`.jpg` / `.png`)** — encode and attach directly via `ImageAttachment` (1 LLM turn, zero tool calls). Note: even in `Research` mode with `pdf` tools present, attaching an image directly does not trigger tool calls unless needed, or you can keep a separate Tier 1 `.spla` for pure-image batches.
2. **PDFs (`.pdf`)** — attach as `new IncomingFileAttachment(fileName, pdfBytes, "application/pdf", FileAttachmentMode.Reference)` so it lands at `attachment://chat/<fileName>`.
   - SPLA automatically injects `ResourceSchemesContributor` and `SPLA.Plugins.Pdf` prompts telling the model that `<attachment ... mode="reference" />` files are readable via `pdf_*` or `resource_read` as both text and rendered PNG page images.
   - If the PDF has a text layer, `pdf_extract_text` / `resource_read(as="text/markdown")` reads it fast; if it is a scan, `pdf_render_pages` / `resource_read(as="image/png")` rasterizes page 1 visually.
   - *(Optional speed optimization)*: if your pipeline knows via a cheap heuristic or scanner source that **100% of PDFs are paper scans**, your host can pre-rasterize page 1 outside the model and pass it as an `ImageAttachment` at **Tier 1** — cutting latency from 2–3 tool turns down to 1 turn. Keep **Tier 2** when mixed digital/multi-page PDFs arrive.

#### `renamer.spla` (Tier 2 — safe universal JPG + PDF profile)

```yaml
version: 1
name: Scan Auto-Renamer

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
  file: false          # isolate model strictly to chat attachments

plugins:
  "*":
    enabled: false
  pdf:
    enabled: true

permissions:
  read: allow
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

#### `prompt.md` (Domain Contract Only — English, No Tool Tutorials)

Notice how `prompt.md` defines **only the classification & naming contract**, without repeating how `resource_read` or `pdf_render_pages` work:

```markdown
Identify the primary document shown in the attached file or image and return a single normalized file stem for renaming.

Extract:
1. Document type in Russian (short standard name: e.g., Счет-фактура, УПД, ТОРГ-12, Акт, Договор, Счет, Паспорт, Доверенность, Письмо, Квитанция).
2. Document number, if present and legible.
3. Document date in `DD.MM.YYYY` format, if present and legible.

Rules:
- Read only what is visibly present or extracted from the document; never invent a number or date.
- Output the Russian document type and Russian prepositions (`№`, `от`) inside the filename even though instructions are in English.
- Replace Windows-forbidden filename characters (`\ / : * ? " < > |`) with spaces or dashes.
- Reply ONLY with the formatted document suffix (no quotes, no explanation, no file extension):
  - Full: `<Type> №<Number> от <DD.MM.YYYY>`
  - Without number: `<Type> от <DD.MM.YYYY>`
  - Type only: `<Type>`
```

#### C# Host Snippet (`SPLA.Runtime`)

```csharp
using var runtime = new AgentRuntime(settings, loggerFactory);
var chats = new ChatRegistry(runtime);

// Fresh chat per file keeps local-model context clean and independent.
var chat = chats.CreateNew($"rename {Path.GetFileName(filePath)}");
string? modelAnswer = null;
using var sub = chat.Feed.Subscribe(ev =>
{
    if (ev is ChatAssistantMessage msg)
        modelAnswer = msg.Message.Content;
});

var ext = Path.GetExtension(filePath).ToLowerInvariant();
var bytes = await File.ReadAllBytesAsync(filePath, ct);

IReadOnlyList<ImageAttachment>? images = ext is ".jpg" or ".jpeg" or ".png"
    ? [new ImageAttachment($"data:image/{(ext == ".png" ? "png" : "jpeg")};base64,{Convert.ToBase64String(bytes)}", Path.GetFileName(filePath))]
    : null;

IReadOnlyList<IncomingFileAttachment>? files = ext == ".pdf"
    ? [new IncomingFileAttachment(Path.GetFileName(filePath), bytes, "application/pdf", FileAttachmentMode.Reference)]
    : null;

await chat.SendAsync(
    text: "Inspect this document and return the normalized filename suffix.",
    permissionHandler: (_, _) => Task.FromResult(PermissionDecision.Allow),
    clarifyHandler: _ => Task.FromResult<string?>(null),
    cancellationToken: ct,
    images: images,
    files: files);

var stamp = File.GetCreationTime(filePath).ToString("yyyy.MM.dd HH-mm"); // note: ':' is invalid in Windows filenames!
var finalStem = SanitizeFileName($"{stamp} {modelAnswer?.Trim()}");
```

*(Windows reminder: `YYYY.MM.DD HH:mm` has a colon `:` which NTFS forbids in filenames — either normalize `HH-mm` / `HH.mm` or sanitize in host C# before `File.Move`.)*

---

### S2 — Vehicle, Cargo Load & License-Plate Vision Recognizer

**Problem:** Analyze frames from a gate/yard camera or uploaded vehicle photos to determine: timestamp, vehicle class (dump truck, flatbed, pickup, loader, passenger car), cargo/body load state (`empty`, `partial`, `full`, `unknown`), and license plate text. Reference worker in this repo: [`demo/workers/VisionAgent/`](../../demo/workers/VisionAgent/README.md).

#### Configuration Choice: **Tier 1 (`Chat` + `capabilities: []` + `reasoning_level: off`)**

- Zero tool definitions in context — maximizes visual token budget and inference speed on local 7B–27B vision models (e.g., Gemma / Qwen-VL).
- Turn off chain-of-thought (`llm.reasoning_level: off`) when latency per frame matters more than extended multi-step prose.
- Set `agent.tool_images: last` and rewind after every frame (`keep_history: 0`), just like `VisionAgent`.

#### `prompt.md` (Example Task Contract)

```markdown
Inspect the attached camera frame for haulage/gate transport monitoring.

Report each visible vehicle using this JSON schema:
{
  "vehicles": [
    {
      "type": "dump_truck | flatbed | pickup | loader | car | other",
      "activity": "standing | moving_uncertain",
      "load_state": "empty | partial | full | not_visible",
      "plate": "exact characters or null if obscured/blurry",
      "confidence": "high | medium | low"
    }
  ]
}

Rules:
- From a single still frame, you cannot verify vehicle motion reliably; output "standing" unless clear motion blur proves travel, to avoid speculative prose.
- Never guess blurred or occluded license-plate digits — return null for "plate" when characters are not clearly readable.
- Return valid JSON only.
```

---

### S5 — Primary Document → Excel/CSV Registry Appender

- **Tier 3** (`mode: Edit`, `capabilities: [core.discipline, core.resources, core.memory, core.blobs]`, `plugins: { "*": false, pdf: true, documents: true }`).
- Attach incoming invoice/contract PDF/DOCX via `FileAttachmentMode.Reference` and pass the target spreadsheet path (or `attachment://project/registry.xlsx`).
- Because `SPLA.Plugins.Documents`'s `default_prompt` already documents `spreadsheet_inspect` → column-header-keyed `spreadsheet_append_rows`, your `prompt.md` only needs to map business field meanings to your spreadsheet's column names (e.g., *"Map counterparty INN to column 'ИНН контрагента', total with VAT to 'Сумма с НДС'"*).

---

### S6 — Embedded App / UI Copilot over NuGet (`IsPackable=true` Core Engine)

- **Mode 2** (`PackNuGet.ps1` → `<PackageReference Include="SPLA.Agent" />`, `<PackageReference Include="SPLA.LLM.OpenAiCompat" />`, etc.).
- Register your app's own narrow `IMcpTool` instances in `McpHost` (following [`AGENTS.md`](../../AGENTS.md) Doctrine: typed arguments, small digests back, bulk payloads via `blob:`/handles) and compose prompts via `AgentContextComposer` + `AgentContributors.Default(...)`.
- Level rarely needed domain tool sets with `toolsets: { <set>: agent_demand }` so small local models stay focused until `toolset_activate` is needed.
