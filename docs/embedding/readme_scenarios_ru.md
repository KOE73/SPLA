# Практические сценарии встраивания (расширяемый каталог)

English version — [`readme_scenarios.md`](readme_scenarios.md).

Здесь реальные прикладные задачи сопоставлены с уровнем конфигурации SPLA (`Tier`), режимом (`agent.mode`), возможностями хоста (`agent.capabilities`), плагинами и управлением контекстом. **Эту таблицу можно и нужно пополнять новыми строками по мере появления новых проектов.**

---

## Матрица сценариев (расширяемая таблица)

| ID | Сценарий | Вход | Ожидаемый выход | Уровень | `agent.mode` | `agent.capabilities` | Плагины / инструменты хоста | Контекст и настройки LLM |
|---|---|---|---|---|---|---|---|---|
| **S1** | **Автоименование документов после сканирования (JPG + цифровой/скан PDF)** | Изображение `.jpg`/`.png` или файл `.pdf` | Нормализованное имя (`YYYY.MM.DD HH-mm <тип> [№<ном>] [от <дата>]`) или JSON | Tier 1 (JPG) / Tier 2 (PDF) | `Research` *(универсально)* или `Chat` *(только фото)* | `[core.discipline, core.resources, core.blobs]` *(+ `resources.file: false`)* | Плагин `pdf` (`pdf_*` + проекции `resource_read` в текст/PNG) | Новый чат на файл (или `Rewind`), `tool_images: last`, `reasoning_level: off` / `low`, `temperature: 0.1` |
| **S2** | **Распознавание транспорта, загруженности и госномеров по картинке** | Кадр с RTSP/USB-камеры или фото (`ImageAttachment`) | Структурированный вердикт: тип ТС, загрузка кузова, госномер/читаемость | Tier 1 | `Chat` | `[]` *(0 инструментов)* | Нет (`"*": false`) | `keep_history: 0` (`chat.Rewind` на каждый кадр), `tool_images: last`, `reasoning_level: off`, `temperature: 0.1` |
| **S3** | **Триаж логов и телеметрии** | Пачка новых строк лога обычным текстом | Короткий вердикт об аномалиях | Tier 0 | `Chat` | `[]` | Нет (`"*": false`) | Периодический `chat.Rewind` по размеру окна (`demo/workers/LogSentry`) |
| **S4** | **Матричный прогон документа по моделям и промптам** | Исходный документ + папка вариантов промпта | Выходные тексты по каждой паре `(промпт, модель)` + токены/время | Tier 0 | `Chat` | `[]` | Нет (`"*": false`) | Отдельный чат на каждую ячейку матрицы (`demo/workers/Summarizer`) |
| **S5** | **Первичный документ → дозапись строки в реестр Excel/CSV** | `.pdf` (текст/скан) или `.docx` + целевая таблица `.xlsx`/`.csv` | Извлечённые реквизиты дописаны по именам столбцов | Tier 3 | `Edit` | `[core.discipline, core.resources, core.memory, core.blobs]` | `pdf`, `documents` | `tool_images: last`, чистый чат на документ/пачку |
| **S6** | **Встроенный ассистент внутри UI-приложения (через NuGet)** | Запрос пользователя + состояние хост-приложения | Инспекция и правка состояния через узкие C#-инструменты хоста | Tier 4 | `Inspect` / `Edit` | `[core.workspace, core.discipline, core.resources, core.memory, core.skills, core.toolsets, core.blobs]` | Свои C# `IMcpTool` в `McpHost` | Кроссплатформенный NuGet-движок ([`PackNuGet.ps1`](../../PackNuGet.ps1)), `agent_demand` для редких наборов |
| **S7** | **Автономная многоролевая разработка и инфраструктура** | Сложная задача по репозиторию, БД или серверам | Изменения кода, тесты, диагностика, ревью между ролями | Tier 5 | `Agent` | *не задано* *(все 16 `core.*`)* | `roslyn`, `sql`, `ssh`, `browser`, `documents`, `pdf` | `agents_md: inject`, `roles: [...]`, `toolsets: agent_demand` / `skill_demand` |
<!-- Шаблон новой строки:
| **S8** | **Название сценария** | Что на входе | Что на выходе | Tier N | Режим | Список capabilities | Плагины / инструменты | Стратегия контекста |
-->

---

## Готовые схемы для ключевых сценариев

### S1 — Автоименование файлов после сканирования (JPG + цифровой и скан-PDF)

**Задача:** Поток со сканера или из папки приносит либо картинки (`.jpg`, `.png`), либо `.pdf` (иногда с текстовым слоем, чаще — чистый скан без текста). Хосту нужно получить имя вида:

`2026.12.18 14-05 ТОРГ-12 №148 от 15.12.2026`

#### Почему оба формата гармонично работают в одной схеме

1. **Картинки (`.jpg` / `.png`)** передаются напрямую в `ImageAttachment` (ответ за 1 обращение к модели).
2. **PDF (`.pdf`)** передаётся через `new IncomingFileAttachment(fileName, pdfBytes, "application/pdf", FileAttachmentMode.Reference)` на адрес `attachment://chat/<fileName>`.
   - Благодаря автогенерации промпта из [`ResourceSchemesContributor`](../../src/agent/SPLA.Agent/Composition/ResourceSchemesContributor.cs) и [`SPLA.Plugins.Pdf/meta.yaml`](../../src/plugins/SPLA.Plugins.Pdf/meta.yaml) модель сразу видит, что тег `<attachment ... mode="reference" />` читается и текстом, и рендером страниц: для текстового PDF сработает `pdf_extract_text` / `resource_read(as="text/markdown")`, а для скана — `pdf_render_pages` / `resource_read(as="image/png")`.
   - *(Опция ускорения)*: если хост точно знает, что **100% входящих PDF — одностраничные сканы**, можно на уровне C#-хоста сразу отрендерить страницу 1 в JPEG/PNG и подать как `ImageAttachment` на **Tier 1** — тогда экономится 1–2 хода вызова инструментов. Если же приходят смешанные/многостраничные PDF — оставляйте **Tier 2** с плагином `pdf`.

#### `renamer.spla` (Tier 2 — универсальный профиль под JPG и PDF)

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
  file: false          # модель видит только переданные ей вложения attachment://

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

#### `prompt.md` (только прикладной контракт — на английском, без пересказа инструментов)

Промпт описывает только то, **что извлечь** и **как отформатировать ответ**:

```markdown
Identify the primary document shown in the attached file or image and return a single normalized file stem for renaming.

Extract:
1. Document type in Russian (short standard name: e.g., Счет-фактура, УПД, ТОРГ-12, Акт, Договор, Счет, Паспорт, Доверенность, Письмо, Квитанция).
2. Document number, if present and legible.
3. Document date in `DD.MM.YYYY` format, if present and legible.

Rules:
- Read only what is visibly present or extracted from the document; never invent a number or date.
- Output the Russian document type and Russian prepositions (`№`, `от`) inside the result even though instructions are in English.
- Replace Windows-forbidden filename characters (`\ / : * ? " < > |`) with spaces or dashes.
- Reply ONLY with the formatted document suffix (no quotes, no explanation, no file extension):
  - Full: `<Type> №<Number> от <DD.MM.YYYY>`
  - Without number: `<Type> от <DD.MM.YYYY>`
  - Type only: `<Type>`
```

#### Код C#-хоста (`SPLA.Runtime`)

```csharp
using var runtime = new AgentRuntime(settings, loggerFactory);
var chats = new ChatRegistry(runtime);

// Отдельный чат на каждый файл держит контекст локальной модели чистым.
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

// В Windows двоеточие в HH:mm запрещено в именах файлов — используйте HH-mm или HH.mm на уровне хоста!
var stamp = File.GetCreationTime(filePath).ToString("yyyy.MM.dd HH-mm");
var finalStem = SanitizeFileName($"{stamp} {modelAnswer?.Trim()}");
```

---

### S2 — Распознавание транспорта, загруженности кузова и госномеров по картинке

**Задача:** По кадру с камеры КПП/площадки или по фотографии определить тип техники (самосвал, бортовой, погрузчик, легковой), степень загрузки кузова и госномер. Живой ориентир в репозитории — [`demo/workers/VisionAgent/`](../../demo/workers/VisionAgent/README.md).

#### Конфигурация: **Tier 1 (`Chat` + `capabilities: []` + `reasoning_level: off`)**

- В запрос не попадает ни одной схемы инструментов — максимум бюджета остаётся под визуальные токены, а модель отвечает за 1 проход.
- `llm.reasoning_level: off` убирает длинные внутренние рассуждения перед JSON.
- `agent.tool_images: last` и `chat.Rewind(userMsgId, before: true)` при `keep_history: 0` не дают прошлым кадрам переполнить окно.

#### Пример `prompt.md`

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
- From a single still frame, vehicle motion cannot be proven reliably; output "standing" unless clear motion blur proves movement.
- Never guess blurred or occluded license-plate digits — return null for "plate" when characters are not clearly readable.
- Return valid JSON only.
```

---

### S5 — Первичный документ → дозапись строки в реестр Excel/CSV

- **Tier 3** (`mode: Edit`, `capabilities: [core.discipline, core.resources, core.memory, core.blobs]`, `plugins: { "*": false, pdf: true, documents: true }`).
- Входящий акт/счёт подаётся через `IncomingFileAttachment(..., FileAttachmentMode.Reference)`, а таблица — путём в рабочей области или `attachment://project/registry.xlsx`.
- `SPLA.Plugins.Documents` уже приносит в автоген промпт схему работы `spreadsheet_inspect` + `spreadsheet_append_rows` по **именам столбцов**, поэтому в `prompt.md` достаточно указать сопоставление бизнес-полей колонкам вашей таблицы.

---

### S6 — Встроенный ассистент внутри приложения на NuGet (`IsPackable=true`)

- **Режим 2** ([`PackNuGet.ps1`](../../PackNuGet.ps1) → `<PackageReference Include="SPLA.Agent" />`, `SPLA.LLM.OpenAiCompat`, `SPLA.MCP.Core`, `SPLA.Domain`, …).
- Приложение-хост регистрирует свои узкие C#-инструменты `IMcpTool` в `McpHost` (строгие типы аргументов, сжатая выдача, тяжёлые данные через `blob:`), а редкие наборы держит на уровне `toolsets: agent_demand`.
