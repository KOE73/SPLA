# Автогенерация промптов и правила C#-интеграции

English version (primary reference for coding agents) — [`readme_prompts_and_api.md`](readme_prompts_and_api.md).

Здесь собрано всё, что касается того, какие части промпта SPLA собирает сам, что должен написать хост/агент-интегратор, и как без ошибок вести цикл `ChatRuntime` / `McpHost` в фоновых и встраиваемых приложениях.

---

## 1. Что SPLA собирает автоматически, а что пишет интегратор

При работе через `AgentRuntime` или прямой сборке через [`AgentContributors.Default`](../../src/agent/SPLA.Agent/Composition/AgentContributors.cs) системный промпт складывается сверху вниз в строгом порядке приоритета:

| № | Вкладчик (`IAgentContributor`) | Собирается сам? | Что попадает в промпт |
|---|---|---|---|
| 1 | `ModeContributor` | Да | Правила режима (`Chat`, `Research`, `Inspect`, `Edit`, `Agent`) |
| 2 | `CoreFeatureContributor` | Да *(по включённым `core.*`)* | Промпты активных возможностей (`core.workspace`, `core.discipline`, `core.memory`, `core.blobs`, …) |
| 3 | `MountsContributor` | Да *(если есть `mounts:`)* | Таблица внешних смонтированных папок |
| 4 | **`InstructionsContributor`** | **Задаёт хост (`.spla`)** | Markdown-файлы из `agent.instructions` — **сюда пишется прикладная задача** |
| 5 | `ProjectAgentsContributor` | Да *(если `agents_md: inject`)* | Корневой `AGENTS.md` (**в фоновых воркерах ставьте `agents_md: ignore`!**) |
| 6 | **`CustomPromptContributor`** | **Задаёт хост / роль** | Переопределение `agent.custom_prompt` или хвост промпта роли |
| 7 | `SkillsContributor` | Да *(если включён `core.skills`)* | Каталог навыков и тело активного навыка |
| 8 | `ToolSetsContributor` | Да *(кроме режима `Chat`)* | Однострочные анонсы наборов уровня `agent_demand` |
| 9 | **`PluginPromptContributor`** | **Да *(от плагинов, кроме `Chat`)*** | `default_prompt` каждого включённого плагина (`pdf`, `documents`, `sql`, …) |
| 10 | `PluginCommandContributor` | Да *(кроме режима `Chat`)* | Список команд интерфейса (`plugin_run_command`) |
| 11 | **`ResourceSchemesContributor`** | **Да *(если включён `core.resources`)*** | Доступные схемы (`attachment://`, `file://`, глаголы) и проекции `resource_read as=` (`application/pdf -> text/markdown \| image/png`) |
| 12 | `WorkingMemoryContributor` | Да *(если включён `core.memory`)* | Снимок `context:*` из KV-памяти (как turn-message) |
| 13 | `ScopedAgentsContributor` | Да *(если `agents_md: inject`)* | Подхваченные по ходу работы подкаталожные `AGENTS.md` |

### Главный вывод

Внешнему агенту **не нужно** вручную описывать в `instructions` или `custom_prompt`, как вызывать `resource_read`, что такое `attachment://` или как инспектировать/рендерить PDF и читать Word/Excel. Пока соответствующие `core.*` и плагины включены в `.spla`, SPLA подставляет их описания, проекции и JSON-схемы **автоматически и согласованно с кодом**.

---

## 2. Пять правил промптов и пользовательских инструментов

По правилам [`agents/sys_prompt_rules.md`](../../agents/sys_prompt_rules.md) и доктрине [`Doctrine.ru.md`](../Doctrine.ru.md):

1. **Весь текст для модели — на английском языке.**
   Системные инструкции, `meta.yaml`, описания своих `IMcpTool` и `Details` пишутся только на английском. Если итоговый ответ нужен на русском (как тип документа в автоименовании `S1`), это требование формулируется по-английски (*"Output the Russian document type..."*).
2. **Не дублировать и не командовать инструментами (`One rule, one location`).**
   Не пишите в `prompt.md` пошаговые приказы «сначала вызови `pdf_inspect`, потом `pdf_render_pages`» — это создаёт конфликт с системными и плагинными блоками. Описывайте **суть задачи, формат результата и граничные случаи**.
3. **Изолируйте воркеры флагом `agent.agents_md: ignore`.**
   Иначе SPLA автоматически подцепит файл `AGENTS.md`, если он случайно окажется рядом с рабочей папкой воркера, и замусорит контекст правилами разработки.
4. **Задавайте явные fallback-значения для слабых локальных моделей.**
   Чётко прописывайте, что возвращать при нечитаемом номере/госномере или отсутствии поля (`null`, пропуск части имени), иначе модель начнёт додумывать.
5. **Узкий интерфейс для своих C# `IMcpTool`.**
   Типизированные параметры (enum/строки/числа), компактная выжимка в ответе, большие данные — через `blob:`/хэндлы, честные `ToolScope` / `ToolEffect` / `ToolRisk`.

---

## 3. Памятка для C#-хоста (жизненный цикл и типовые грабли)

1. **Секреты регистрируются до чтения настроек:**
   Вызывайте `SPLA.Secrets.Dpapi.DpapiSecrets.Register();` (на Windows) до `ConfigLoader.LoadAndResolve(...)`, иначе ссылки `secret:...` в `connections` не раскроются.
2. **Разрешения в безголовом (headless) режиме:**
   - Задавайте явную политику `permissions:` в `.spla` (`read: allow`, `write: deny/allow`, `shell: deny`, `internet: deny`).
   - В `SendAsync` передавайте детерминированный `permissionHandler` (например, `Deny` на всё, что не разрешено матрицей `.spla`, либо явный whitelist).
3. **Выключайте `core.clarify` в фоновых воркерах:**
   Не включайте `core.clarify` в `agent.capabilities` и передавайте `_ => Task.FromResult<string?>(null)` в `clarifyHandler`, чтобы модель никогда не останавливалась с вопросом к человеку.
4. **Выбор способа подачи вложений (`IncomingFileAttachment` vs `ImageAttachment`):**
   - `FileAttachmentMode.Reference` — для бинарных документов (`.pdf`, `.docx`, `.xlsx`) и крупных файлов: SPLA сразу кладёт байты в `attachment://chat/<name>`, а модель видит `<attachment ... mode="reference" />` и читает через `resource_read` / `pdf_*` / `document_*`.
   - `FileAttachmentMode.Inline` — только для небольших текстовых файлов (`.csv`, `.xml`, `.rdl`, `.txt`, `.json`, поддерживаются UTF-8, UTF-16 BOM и Windows-1251), чтобы текст попал сразу в сообщение без лишнего хода.
   - `ImageAttachment` (`data:image/jpeg;base64,...` с явным `Label`) — когда вход уже является картинкой (кадр камеры, скан JPG/PNG).
5. **Подписка на результат через `ChatFeed`:**
   Подписывайтесь на `chat.Feed.Subscribe(...)` **до** вызова `await chat.SendAsync(...)` (и отписывайтесь через `using`): финальный текст приходит в `ChatAssistantMessage`, стриминг — в `ChatDelta`, расход токенов — в `ChatLlmTurn`.
6. **Гигиена контекста при потоковой обработке:**
   Создавайте новый чат на каждый файл (`chats.CreateNew(...)` — для отсутствия истории на диске можно использовать `MemoryProjectBackend`) или откатывайте историю после кадра через `chat.Rewind(userMsgId, before: true)`, как в [`VisionAgent/Program.cs`](../../demo/workers/VisionAgent/Program.cs). В паре с рендерингом PDF/картинок включайте `agent.tool_images: last`.
7. **Скорость ответа (`llm.reasoning_level`):**
   Модели с режимом рассуждений (`Gemma`, `Qwen`, `gpt-oss`) могут тратить кратно больше токенов и времени на размышления над простым кадром или сканом. Для потоковых воркеров ставьте `llm.reasoning_level: off` (Tier 0/1) или `low` (Tier 2).
