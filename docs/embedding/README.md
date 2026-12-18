# Embedding SPLA in External Applications

This folder is the dedicated guide for developers and coding agents embedding **SPLA** into external `.NET` applications, services, or automation pipelines.

Русская версия — [`README.ru.md`](README.ru.md).

---

## Navigation

| Document | Audience & Purpose |
|---|---|
| [`README.md`](README.md) *(this file)* | Overview of the three integration modes (Full `SPLA.Runtime`, NuGet Core Engine, Out-of-Process CLI/MCP) |
| [`readme_tiers.md`](readme_tiers.md) | Configuration spectrum from **Tier 0 (Bare LLM, zero tools)** through **Tier 5 (Max-Max autonomous multi-role agent)**, with copy-paste `.spla` profiles and full `core.*` / plugin catalog |
| [`readme_scenarios.md`](readme_scenarios.md) | Extensible catalog of practical embedding scenarios (`S1`–`S7`), including end-to-end blueprints for **Post-Scan JPG/PDF Auto-Renaming** and **Vehicle / Load / License-Plate Vision Recognition** |
| [`readme_prompts_and_api.md`](readme_prompts_and_api.md) | Prompt auto-generation vs task prompts (`AgentContributors`), local-model context discipline, `SendAsync(..., images, files)` attachments, headless handlers, and `ChatFeed` output capture |

---

## Choosing an Integration Mode

SPLA supports three distinct ways to live inside (or beside) a host application. Pick the narrowest boundary that satisfies your runtime and platform constraints:

| Integration Mode | What You Reference / Call | Supported Targets | Built-in Tools & Plugins | Typical Hosts |
|---|---|---|---|---|
| **1. In-Process Full Runtime** *(recommended when on `net10.0` with local `.spla` + `plugins/`)* | Project reference to `SPLA.Runtime` (+ optional `SPLA.Secrets.Dpapi` on Windows) | `net10.0` / `net10.0-windows` | Full `core.*` capabilities + all DLL plugins (`pdf`, `documents`, `sql`, `onec`, `geometry`, etc.) + `attachment://` store | Desktop/server workers (`demo/workers/VisionAgent`, `LogSentry`, `Summarizer`), background services, document pipelines |
| **2. Pure Cross-Platform NuGet Engine** *(no `SPLA.Runtime`, no plugin DLLs)* | NuGet packages packed by [`PackNuGet.ps1`](../../PackNuGet.ps1) (see [`ADR_20261211-2`](../adr/ADR_20261211-2_build_embeddable-nuget-packages.md)) | `net10.0`, `net11.0`, `net11.0-android`, MAUI Blazor Hybrid | `ConversationOrchestrator`, `AgentContextComposer`, `McpHost`, `PermissionManager`, `ToolSetRegistry`, `AttachmentResourceProvider` + **your own C# `IMcpTool`s** | Cross-platform UI apps (Windows + Android), e.g. `NaCBORUIDesigner`, embedding an in-app AI copilot via `<PackageReference>` |
| **3. Out-of-Process Head / CLI / MCP** | Spawn `SPLA.CLI chat run` / `spla serve` or connect as an MCP client/server (`/mcp`) | Any OS / any language | Full CLI/service runtime in a separate OS process | Non-.NET apps, batch scripts, isolated worker processes |

### Important Packaging Boundary (`IsPackable`)

Per [`Directory.Build.props`](../../Directory.Build.props) and [`PackNuGet.ps1`](../../PackNuGet.ps1), **only 9 cross-platform `net10.0` core libraries currently opt into `<IsPackable>true</IsPackable>`**:

- `SPLA.Domain`, `SPLA.Observability`, `SPLA.Library`, `SPLA.MCP.Core`, `SPLA.Agent`
- `SPLA.LLM.OpenAiCompat`, `SPLA.LLM.OpenRouter`
- `SPLA.Mcp`, `SPLA.Mcp.Client`

`SPLA.Runtime` and `SPLA.Plugins.*` (`SPLA.Plugins.Pdf`, `SPLA.Plugins.Documents`, etc.) have **`IsPackable=false`** and are consumed via `<ProjectReference>` + adjacent `plugins/<id>/` output folders (as in [`demo/workers/`](../../demo/workers/)). If an embedded consumer only uses the 9 NuGet packages, `ResourceReadTool`, `AttachmentResourceProvider`, and host-registered `IMcpTool`s are included, while DLL plugins (`pdf`, `documents`) require either referencing those projects / deploying their plugin folder or supplying host-side tools/converters.

---

## Minimal In-Process `SPLA.Runtime` Example

```csharp
using Microsoft.Extensions.Logging;
using SPLA.Domain.Models;
using SPLA.Domain.Settings;
using SPLA.MCP.Core.Permissions;
using SPLA.Runtime;

SPLA.Secrets.Dpapi.DpapiSecrets.Register(); // Windows secret: store support
var settings = ConfigLoader.LoadAndResolve("worker.spla");

using var runtime = new AgentRuntime(settings, loggerFactory);
var chat = new ChatRegistry(runtime).CreateNew("task-1");

string? finalAnswer = null;
using var sub = chat.Feed.Subscribe(ev =>
{
    if (ev is ChatAssistantMessage msg)
        finalAnswer = msg.Message.Content;
});

await chat.SendAsync(
    text: "Process the attached document according to instructions.",
    permissionHandler: (def, _) => Task.FromResult(PermissionDecision.Deny),
    clarifyHandler: _ => Task.FromResult<string?>(null),
    cancellationToken: ct,
    images: null,
    files: [new IncomingFileAttachment("scan.pdf", pdfBytes, "application/pdf", FileAttachmentMode.Reference)]);
```

Next steps:
- Pick your exact capability & plugin footprint in [`readme_tiers.md`](readme_tiers.md).
- Find or add your use case in [`readme_scenarios.md`](readme_scenarios.md).
- Check prompt auto-generation rules and C# lifecycle details in [`readme_prompts_and_api.md`](readme_prompts_and_api.md).
