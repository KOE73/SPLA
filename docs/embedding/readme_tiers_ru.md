# Уровни конфигурации (от базовой модели до макс-макс)

English version — [`readme_tiers.md`](readme_tiers.md).

Один из базовых принципов SPLA ([`Doctrine.ru.md`](../Doctrine.ru.md)) — **не тратить контекстное окно на инструменты, которые не нужны задаче**. На локальных моделях (4B–32B) каждая лишняя схема инструмента снижает точность вызова нужных функций. Выбирайте минимальный уровень, закрывающий сценарий.

---

## Сводная таблица уровней

| Уровень | Название | `agent.mode` | `agent.capabilities` | `plugins` | `agents_md` | Нагрузка на контекст | Когда выбирать |
|---|---|---|---|---|---|---|---|
| **Tier 0** | **Голая текстовая LLM** | `Chat` | `[]` *(пусто)* | `"*": false` | `ignore` | Минимальная (только промпт задачи) | Триаж логов, классификация текста, саммаризация (`LogSentry`, `Summarizer`) |
| **Tier 1** | **Чистый Vision-ход** | `Chat` | `[]` *(пусто)* | `"*": false` | `ignore` | Минимальная (только кадры `ImageAttachment`) | Анализ кадров с камер/фото, распознавание транспорта, автоименование уже готовых JPG/PNG (`VisionAgent`) |
| **Tier 2** | **Чтение вложений и сканов (Read-Only)** | `Research` | `[core.discipline, core.resources, core.blobs]` *(опционально `resources.file: false`)* | `"*": false`, плюс `pdf` / `documents` | `ignore` | Низкая (`resource_*` + `pdf_*` / `document_*`) | Смешанное автоименование JPG + PDF (цифровых и сканов), чтение `.docx`/`.xlsx`/`.csv`/`.pdf` без доступа к ФС |
| **Tier 3** | **Структурированный приём и запись** | `Edit` | `[core.discipline, core.resources, core.memory, core.blobs]` *(при необходимости `core.files`)* | `"*": false`, плюс `pdf`, `documents` | `ignore` | Средняя | Извлечение полей из актов/счетов и дозапись строк в реестры `.xlsx`/`.csv` |
| **Tier 4** | **Встроенный ассистент приложения** | `Inspect` или `Edit` | `[core.workspace, core.discipline, core.resources, core.memory, core.skills, core.toolsets, core.clarify, core.blobs]` | Выбранные плагины через `toolsets: agent_demand` / `skill_demand` + **свои C# `IMcpTool`** | `ignore` или `inject` | Средняя (растёт по запросу) | Встраивание в UI/десктоп/MAUI по NuGet с инструментами самого приложения или выборочными плагинами (`sql`, `onec`, `geometry`) |
| **Tier 5** | **Макс-Макс автономный агент** | `Agent` | *не задано* *(все 16 `core.*` включены)* | Все нужные (`roslyn`, `ssh`, `browser`, `sql`, `documents`, `pdf`, …) | `inject` | Высокая (нужно окно 16k–128k+) | Автономная разработка, многоролевые команды (`roles` + `agent_correspond`), shell и подагенты |

---

## Готовые `.spla`-шаблоны по уровням

### Tier 0 — Голая текстовая модель (0 инструментов)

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

> Почему важно явно писать `capabilities: []`? Если ключ `agent.capabilities` отсутствует, SPLA включает **все 16** встроенных возможностей. Даже в режиме `Chat` при этом останутся инструменты уровня `Agent` (`agent_memory_*`, `skill_*`, `toolset_*`, `context_checkpoint_*`, `image_view`). Пустой список `[]` гарантирует полностью пустой список `tools`.

---

### Tier 1 — Чистый Vision-ход (0 инструментов + картинки)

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

- Кадры передаются в `images: [new ImageAttachment(dataUrl, "frame.jpg")]`.
- Между кадрами/файлами делайте `chat.Rewind(userMsgId, before: true)` или создавайте новый чат, чтобы прошлые изображения не переполняли окно.

---

### Tier 2 — Чтение вложений и сканов (`attachment://` + PDF / Documents)

Оптимальный уровень, когда на вход приходят **произвольные файлы** (`.pdf` с текстом или без, `.docx`, `.xlsx`, `.csv`, `.rdl`, картинки):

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
  file: false         # опциональный контур безопасности: разрешён только attachment://, доступ к ФС хоста закрыт

plugins:
  "*":
    enabled: false
  pdf:
    enabled: true     # pdf_inspect, pdf_extract_text, pdf_render_pages + проекции application/pdf -> text/image
  documents:
    enabled: false    # включите, если также приходят .docx / .xlsx / .csv

permissions:
  read: allow         # автономное чтение переданных вложений без всплывающих вопросов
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

Важные детали:
- Почему **`Research`**, а не `Chat`? В режиме `Chat` фильтр [`ToolModeFilter`](../../src/agent/SPLA.Agent/ToolModeFilter.cs) блокирует все `Project`-инструменты чтения (`resource_read`, `pdf_*`, `document_*`). Режим `Research` разрешает чтение, но по-прежнему запрещает запись файлов, shell и сетевые мутации.
- Флаг `resources.file: false` удобно включать, когда все файлы подаются через `IncomingFileAttachment` (`attachment://chat/...`), чтобы агент физически не мог заглядывать в каталог проекта.

---

### Tier 3 — Структурированный приём и контролируемая запись

Подходит для задач «прочитать PDF/DOCX → извлечь реквизиты → дописать строку в `.xlsx`/`.csv` реестр»:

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

### Tier 4 — Встроенный ассистент приложения (свои C# инструменты + наборы по требованию)

Для интерактивного чата внутри другого приложения, где часть тяжёлых инструментов скрыта до вызова `toolset_activate`:

```yaml
version: 1
name: Embedded App Copilot

agent:
  mode: Inspect          # или Edit, если ассистент напрямую меняет модель приложения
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
  sql: agent_demand      # в промпте — 1 строка до вызова toolset_activate
  documents: enabled     # схемы раскрыты сразу

plugins:
  "*":
    enabled: false
  documents:
    enabled: true
  sql:
    enabled: true
```

---

### Tier 5 — Макс-Макс (автономный многоролевой агент)

```yaml
version: 1
name: Autonomous Workspace

agent:
  mode: Agent
  agents_md: inject
  # capabilities не задано -> включены все 16 встроенных возможностей core.*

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

## Справочник возможностей хоста (`core.*`)

Полный канонический список из [`AgentFeatureCatalog.Order`](../../src/core/SPLA.MCP.Core/Agent/AgentFeatureCatalog.cs):

| ID возможности | Что даёт (инструменты) | Зависимости и примечания |
|---|---|---|
| `core.workspace` | Контекст проекта, время: `get_context`, `get_current_date_time` | Нужен при работе с реальным проектом; в одноразовых воркерах часто лишний |
| `core.discipline` | Базовые правила поведения (не выдумывать вызовы, стоп при нехватке инструмента) | *Без инструментов*; рекомендуется с Tier 2 |
| `core.files` | Прямой доступ к дискам проекта: `fs_list`, `fs_read`, `fs_search_text`, `fs_find_files`, `fs_create`, `fs_patch`, `fs_write`, `fs_delete`, `image_view` | Не включайте, если воркер должен видеть только `attachment://` |
| `core.resources` | Унифицированные адреса `scheme://path`: `resource_read` (с проекцией `as`), `resource_exists`, `resource_list`, `resource_write`, `resource_delete`, `resource_mkdir` | Обязателен для чтения вложений `FileAttachmentMode.Reference` (`attachment://`) |
| `core.shell` | Оболочка ОС: `system_run_shell`, `system_resume_shell`, `system_kill_shell` | Только для доверенных задач с режимом `Edit`/`Agent` |
| `core.web` | HTTP-чтение: `web_fetch` (с проверкой `trusted_domains`) | — |
| `core.memory` | Двухуровневая KV-память (`session` / `project`): `agent_memory_set/get/delete/list/clear` | Полезно для многошаговых задач |
| `core.checkpoints` | Контрольные точки и откат контекста: `context_checkpoint_set/restore`, `mark_set/rollback` | Автоматически включает `core.memory` |
| `core.skills` | Библиотека навыков: `skill_activate`, `skill_deactivate`, `skill_read_resource`, `skill_find` | — |
| `core.toolsets` | Управление наборами инструментов: `toolset_activate`, `toolset_deactivate` | Нужен при `toolsets.* = agent_demand` |
| `core.spawn` | Порождение одноразовых подагентов: `agent_spawn`, `agent_spawn_batch` | Автоматически включает `core.roles` (`role_list`) |
| `core.correspond` | Межчатовая переписка ролей: `agent_correspond`, `agent_introduce`, виртуальные `reply_*` | Автоматически включает `core.roles` (`role_list`) |
| `core.clarify` | Вопрос пользователю с ожиданием ответа: `agent_clarify` | **Держите выключенным в фоновых/безголовых воркерах** |
| `core.blobs` | Просмотр выгруженных в блобы больших данных: `blob_peek`, `blob_grep` | Полезно вместе с `resource_read` и `pdf_render_pages` |
| `core.background_tasks` | Фоновые вызовы (`background: true`): `task_list`, `task_output`, `task_cancel` | Для долгих сценариев Tier 4/5 |
| *(неявный)* `core.roles` | Справочник ролей (`role_list`) | Вручную не включается; подтягивается через `core.spawn` / `core.correspond` |

## Справочник плагинов (`src/plugins/`)

| ID плагина | Инструменты / конвертеры | Когда включать |
|---|---|---|
| `pdf` | `pdf_inspect`, `pdf_extract_text`, `pdf_render_pages` + проекции `application/pdf` → `text/markdown`, `text/plain`, `application/json`, `image/png` | Работа с цифровыми и скан-PDF |
| `documents` | `document_extract`, `spreadsheet_inspect`, `spreadsheet_read_rows`, `spreadsheet_append_rows` + конвертеры `.docx` | Чтение Word (`.docx`) и таблиц `.xlsx`/`.csv`/`.tsv` |
| `sql` | `sql_connections`, `sql_test_connection`, `sql_schema`, `sql_query`, `sql_query_plan`, `sql_execute`, `sql_verify_context` | Инспекция и запросы к БД |
| `ssh` | `ssh_list_hosts`, `ssh_run`, `ssh_sessions`, `ssh_session_exec/wait/send/close` | Выполнение команд на удалённых серверах |
| `network` | Сетевая диагностика: `network_*` | Проверка доступности, DNS, портов, TLS |
| `roslyn` | `roslyn_compile_check`, `roslyn_script_run`, `roslyn_project_build/run/test` | Компиляция и тестирование C# / .NET |
| `browser` | Автоматизация Chromium через Playwright (`browser_*`) | Взаимодействие со сложными веб-сайтами |
| `browser_screencast` | Встроенный просмотрщик браузера (`browser_screencast_info`) | Интерактивная веб-панель |
| `android` | Работа с устройствами Android (`adb` / `scrcpy`) | Управление Android-устройствами |
| `geometry` | Сетка координат, пробы и визуальная инспекция графики (`geometry_*`) | Измерения и разметка на изображениях |
| `onec` | Индекс и граф зависимостей конфигурации 1С (`onec_*`) | Анализ исходников 1С |
