# Встраивание SPLA во внешние приложения

Эта папка — выделенный справочник для разработчиков и кодинг-агентов, которые встраивают **SPLA** как компонент во внешние `.NET`-приложения, сервисы и конвейеры автоматизации.

English version (primary reference for coding agents) — [`README.md`](README.md).

---

## Навигация

| Документ | Назначение |
|---|---|
| [`README.ru.md`](README.ru.md) *(этот файл)* | Три способа встраивания (полный `SPLA.Runtime`, NuGet-ядро движка, внешний процесс CLI/MCP) и границы упаковки |
| [`readme_tiers_ru.md`](readme_tiers_ru.md) | Спектр конфигураций от **Tier 0 (голая модель без инструментов)** до **Tier 5 (максимальный многоролевой агент)**, шаблоны `.spla` и справочник всех `core.*` возможностей и плагинов |
| [`readme_scenarios_ru.md`](readme_scenarios_ru.md) | Расширяемый каталог практических сценариев (`S1`–`S7`) и готовые схемы для **автоименования сканов JPG/PDF** и **распознавания транспорта / загруженности / номеров** |
| [`readme_prompts_and_api_ru.md`](readme_prompts_and_api_ru.md) | Что автогенерирует SPLA vs что пишет интегратор, правила промптов под локальные модели, подача файлов/картинок и работа с `ChatFeed` в C# |

---

## Выбор способа встраивания

Выберите самую узкую границу, достаточную для вашей платформы и задачи:

| Режим встраивания | Что подключается | Целевые платформы | Встроенные инструменты и плагины | Типичные хосты |
|---|---|---|---|---|
| **1. Полный рантайм в процессе** *(рекомендуется на `net10.0` с `.spla` и `plugins/`)* | `<ProjectReference>` на `SPLA.Runtime` (+ опционально `SPLA.Secrets.Dpapi` на Windows) | `net10.0` / `net10.0-windows` | Все возможности `core.*` + любые DLL-плагины (`pdf`, `documents`, `sql`, `onec`, `geometry` и т.д.) + `attachment://` | Консольные и фоновые воркеры ([`demo/workers/`](../../demo/workers/)), сервисы обработки документов, десктопные обработчики |
| **2. Кроссплатформенное NuGet-ядро** *(без `SPLA.Runtime` и DLL-плагинов)* | NuGet-пакеты из [`PackNuGet.ps1`](../../PackNuGet.ps1) (см. [`ADR_20261211-2`](../adr/ADR_20261211-2_build_embeddable-nuget-packages.md)) | `net10.0`, `net11.0`, `net11.0-android`, MAUI Blazor Hybrid | `ConversationOrchestrator`, `AgentContextComposer`, `McpHost`, `PermissionManager`, `ToolSetRegistry`, `AttachmentResourceProvider` + **свои C# `IMcpTool`** | Кроссплатформенные приложения (Windows + Android), например `NaCBORUIDesigner`, с собственным набором узких инструментов приложения |
| **3. Внешний процесс CLI / MCP** | Запуск `SPLA.CLI chat run` / `spla serve` или подключение по `/mcp` | Любая ОС / любой язык | Весь стек SPLA в отдельном процессе | Скрипты, не-.NET приложения, изолированные воркеры |

### Важная граница NuGet-упаковки (`IsPackable`)

Согласно [`Directory.Build.props`](../../Directory.Build.props) и [`PackNuGet.ps1`](../../PackNuGet.ps1), в локальный NuGet-фид собираются **ровно 9 кроссплатформенных библиотек ядра `net10.0`**:

- `SPLA.Domain`, `SPLA.Observability`, `SPLA.Library`, `SPLA.MCP.Core`, `SPLA.Agent`
- `SPLA.LLM.OpenAiCompat`, `SPLA.LLM.OpenRouter`
- `SPLA.Mcp`, `SPLA.Mcp.Client`

Проекты `SPLA.Runtime` и `SPLA.Plugins.*` (`SPLA.Plugins.Pdf`, `SPLA.Plugins.Documents` и др.) имеют **`IsPackable=false`** и подключаются через `<ProjectReference>` с развёрнутой папкой `plugins/<id>/` рядом с приложением (как в [`demo/workers/`](../../demo/workers/)). Если внешний проект сидит только на 9 NuGet-пакетах, в ядре уже есть `ResourceReadTool`, `AttachmentResourceProvider` и регистрация собственных `IMcpTool`, но плагины `pdf`/`documents` в NuGet-пакеты не упакованы.

---

## Минимальный каркас на `SPLA.Runtime`

```csharp
using Microsoft.Extensions.Logging;
using SPLA.Domain.Models;
using SPLA.Domain.Settings;
using SPLA.MCP.Core.Permissions;
using SPLA.Runtime;

SPLA.Secrets.Dpapi.DpapiSecrets.Register(); // доступ к secret: в Windows DPAPI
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

Дальше:
- Выберите профиль от базового до максимального в [`readme_tiers_ru.md`](readme_tiers_ru.md).
- Посмотрите или дополните таблицу задач в [`readme_scenarios_ru.md`](readme_scenarios_ru.md).
- Проверьте правила составления промпта и жизненного цикла в [`readme_prompts_and_api_ru.md`](readme_prompts_and_api_ru.md).
