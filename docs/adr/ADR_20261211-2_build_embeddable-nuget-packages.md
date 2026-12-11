# ADR_20261211-2_build — контур NuGet-упаковки встраиваемого движка SPLA

Статус: **принято**

> В контексте **перевода внешних .NET-проектов экосистемы (в первую очередь кроссплатформенного .NET 11 MAUI Blazor Hybrid приложения `NaCBORUIDesigner` для Windows и Android) с межрепозиторных `<ProjectReference>` на чистые `<PackageReference>`**, столкнувшись с тем, что **в SPLA не было единого правила `IsPackable` и общих метаданных пакета, а 6 целевых встраиваемых библиотек тянут по `<ProjectReference>` ещё три базовых проекта (`SPLA.MCP.Core`, `SPLA.Library`, `SPLA.Observability`) при разбросе версии `Microsoft.Extensions.Logging.Abstractions` (9.0.0 в `src/llm` против 10.0.0 в остальном решении)**, мы решили **задать `IsPackable=false` по умолчанию в `Directory.Build.props` с общими метаданными пакета (`PackageId`, `Version`, `PackageLicenseExpression`, символы), включить `IsPackable=true` ровно для замкнутого графа из 9 библиотек, выровнять `Microsoft.Extensions.Logging.Abstractions` на `10.0.0` и добавить воспроизводимый скрипт `PackNuGet.ps1` для сборки локального фида (`C:\GitKOE\local\nuget` по умолчанию)**, чтобы **потребители на `net10.0` и `net11.0` подключали встраиваемый движок без сбоев восстановления транзитивных зависимостей и без случайной публикации сервисных/плагинных сборок**, приняв **явное перечисление `IsPackable=true` во всех 9 проектах замкнутого графа и переключение `Directory.Build.props` на `VersionPrefix`/`VersionSuffix`**.

---

## 1. Контекст

Внешние проекты переходят с прямых `<ProjectReference>` на `<PackageReference>` через локальный NuGet-фид на этапе разработки (`C:\GitKOE\local\nuget`) и далее через `NuGet.org` (GitHub Packages отклонён, так как требует токен `read:packages` даже для публичных пакетов).

Анализ графа `<ProjectReference>` шести запрошенных входных библиотек (`SPLA.Domain`, `SPLA.Agent`, `SPLA.LLM.OpenAiCompat`, `SPLA.LLM.OpenRouter`, `SPLA.Mcp.Client`, `SPLA.Mcp`) показал:

- `SPLA.Agent` ссылается на `SPLA.Domain`, `SPLA.MCP.Core`, `SPLA.Observability`;
- `SPLA.Mcp.Client` ссылается на `SPLA.Domain`, `SPLA.MCP.Core`;
- `SPLA.MCP.Core` ссылается на `SPLA.Domain`, `SPLA.Library`, `SPLA.Observability`;
- `SPLA.Library` ссылается на `SPLA.Domain`;
- `SPLA.LLM.OpenRouter` ссылается на `SPLA.Domain`, `SPLA.LLM.OpenAiCompat`;
- `SPLA.LLM.OpenAiCompat` и `SPLA.Mcp` ссылаются на `SPLA.Domain`.

Без публикации промежуточных пакетов `SPLA.MCP.Core`, `SPLA.Library` и `SPLA.Observability` установка `SPLA.Agent` или `SPLA.Mcp.Client` через NuGet завершается ошибкой `NU1101` (при этом зашивать их DLL внутрь `SPLA.Agent.nupkg` нельзя: `SPLA.MCP.Core` используется обоими пакетами и экспортирует публичные типы `McpHost`, `PermissionManager`, `ToolSetRegistry`, `IMcpTool`).

Кроме того, в `.NET SDK` проекты библиотек по умолчанию имеют `IsPackable=true`, поэтому `dotnet pack SPLA.slnx` пытался бы упаковать ~30 проектов включая `SPLA.Service`, плагины и Windows-специфичные сборки. А в `Directory.Build.props` свойство `<Version>` было задано жёстко без `$(VersionSuffix)`, что мешало локальным пререлизным версиям при тестировании через локальный фид.

---

## 2. Принятые решения

| Решение | Обоснование |
|---|---|
| **`<IsPackable>false</IsPackable>` по умолчанию в `Directory.Build.props`** и общие метаданные пакета (`PackageId`, `Authors`, `Company`, `Product`, `Copyright`, `PackageLicenseExpression=MIT`, `PackageProjectUrl`, `RepositoryUrl`, `PackageTags`, `IncludeSymbols=true`, `SymbolPackageFormat=snupkg`) | Исключает случайную упаковку приложений, плагинов, `SPLA.Service` и платформенных сборок; единая точка правды для лицензии и авторства |
| **Явный `<IsPackable>true</IsPackable>` и свой `<Description>` у замкнутого графа из 9 кроссплатформенных `net10.0`-библиотек**: `SPLA.Domain`, `SPLA.Observability`, `SPLA.Library`, `SPLA.MCP.Core`, `SPLA.Agent`, `SPLA.LLM.OpenAiCompat`, `SPLA.LLM.OpenRouter`, `SPLA.Mcp.Client`, `SPLA.Mcp` | Замыкает все транзитивные `<ProjectReference>` без единой утечки на непакуемые проекты, без Windows-зависимостей и без `Microsoft.AspNetCore.App`, обеспечивая совместимость с потребителями на `net10.0` и `net11.0` (включая `net11.0-windows` и `net11.0-android`) |
| **Выровнять `Microsoft.Extensions.Logging.Abstractions` до `10.0.0`** во всех `src/llm/*.csproj` | Убирает ошибки понижения версии `NU1605` (включая `SPLA.LLM.LMStudio` и `SPLA.LLM.LocalAI`, ссылающиеся на `SPLA.LLM.OpenAiCompat`) |
| **`VersionPrefix` + опциональный `VersionSuffix` в `Directory.Build.props`** при сохранении `VersionMajor`/`VersionMinor`/`VersionBuild` и четырёхкомпонентных `AssemblyVersion`/`FileVersion` | Не нарушает `release.yml` и политику версий из `agents/release.md` (когда `VersionSuffix` пуст, версия идентична прежней), но позволяет собирать локальные пререлизные пакеты (`-VersionSuffix local.1`) с согласованными зависимостями между пакетами |
| **Скрипт `PackNuGet.ps1` в корне репозитория** с параметром `-OutputDir` (по умолчанию `C:\GitKOE\local\nuget`), `-VersionSuffix`, `-ClearCache` | Динамически обнаруживает проекты с `<IsPackable>true</IsPackable>` под `src/` (без дублирования списка проектов), быстро пакует только движок без запуска сборки `web/` и `SPLA.Service` |

---

## 3. Последствия

**Что стало можно.**

- Сборка и публикация всех 9 пакетов в локальный фид `C:\GitKOE\local\nuget` (или любой каталог через `-OutputDir`) выполняется одной командой за несколько секунд без сборки `web/`, плагинов и Avalonia UI.
- Потребители на `net10.0` и `net11.0` могут подключать `SPLA.Domain`, `SPLA.Agent`, `SPLA.LLM.OpenAiCompat`, `SPLA.LLM.OpenRouter`, `SPLA.Mcp.Client`, `SPLA.Mcp` через `<PackageReference>` с полным разрешением транзитивных зависимостей.

**Чем платим.**

- При добавлении новой `<ProjectReference>` в любой из 9 публикуемых проектов необходимо либо добавить `<IsPackable>true</IsPackable>` целевому проекту (убедившись в его кроссплатформенности), либо не вводить такую зависимость.
- При локальной переупаковке без смены `-VersionSuffix` потребителю требуется очищать локальный кэш пакетов (`-ClearCache` в `PackNuGet.ps1`), чтобы NuGet подхватил обновлённый `.nupkg` той же версии.

---

## 4. Отвергнутые варианты

| Вариант | Почему нет |
|---|---|
| **Публиковать только 6 запрошенных пакетов, не включая `SPLA.MCP.Core`, `SPLA.Library`, `SPLA.Observability`** | Сломает `dotnet restore` у любого потребителя `SPLA.Agent` или `SPLA.Mcp.Client` с ошибкой `NU1101`, так как `dotnet pack` превращает `<ProjectReference>` в NuGet-зависимости |
| **Зашивать `SPLA.MCP.Core.dll` / `SPLA.Library.dll` / `SPLA.Observability.dll` внутрь `SPLA.Agent.nupkg`** | Ломает типовую идентичность и создаёт конфликт сборок при совместном подключении `SPLA.Agent` и `SPLA.Mcp.Client` (оба экспонируют и используют публичные контракты `SPLA.MCP.Core`) |
| **Использовать `GitHub Packages` как промежуточный публичный фид** | Требует токен `read:packages` даже для публичных пакетов, усложняя восстановление в чистых окружениях; выбраны локальный каталог-фид + `NuGet.org` после стабилизации |
| **Вызывать `dotnet pack SPLA.slnx` в `PackNuGet.ps1`** | Даже при `IsPackable=false` решение запускает полную сборку `SPLA.Service` (включая `npm run build` фронтенда), Avalonia и всех плагинов, что излишне для упаковки встраиваемого движка |
