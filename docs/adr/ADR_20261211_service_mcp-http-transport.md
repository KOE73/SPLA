# ADR_20261211_service — перенос HTTP-фрейминга MCP и чисто-BCL loopback-сервера в `SPLA.Mcp`

Статус: **принято**

> В контексте **встраивания библиотечного ядра SPLA во внешние кроссплатформенные приложения (включая `NaCBORUIDesigner` на .NET 11 MAUI Blazor Hybrid), где уже готовый HTTP/SSE-фрейминг `POST /mcp` был заперт как `internal`/`private` внутри тяжёлого ASP.NET-хоста `SPLA.Service`**, столкнувшись с тем, что **внешний потребитель не может и не должен тянуть `Microsoft.AspNetCore.App`, `SPLA.Runtime`, `AgentRuntimeRegistry` и файловую модель `.spla` ради публикации своего `IToolHost` по локальному HTTP MCP**, мы решили **поднять транспортно-независимый адаптер `McpHttpHandler` (`PendingLineReader`, `CapturingWriter`, потоковый `SseWriter`) и минимальный loopback-слушатель `McpHttpServer` на чистом `TcpListener` в лёгкую библиотеку `SPLA.Mcp` (только BCL + `SPLA.Domain`), приведя ответ на JSON-RPC notification к `202 Accepted` и переведя `SPLA.Service` на тот же механизм**, чтобы **любое .NET-приложение могло одной строкой поднять стандартный Streamable HTTP `/mcp` поверх своего `IToolHost` без нативных прослоек и без дублирования фрейминга в `SPLA.Service`**, приняв **сопровождение собственного компактного HTTP/1.1 парсера для loopback `/mcp` вместо `HttpListener` и Kestrel**.

---

## 1. Контекст

`SPLA.Mcp` уже содержит транспортно-независимый движок `McpStdioServer(IToolHost host, Func<IEnumerable<ToolDefinition>> listTools, ...)`, работающий поверх `TextReader`/`TextWriter` и поддерживающий `initialize`, `tools/list`, `tools/call`, прогресс через `ProgressScope` (`_meta.progressToken`), отмену (`notifications/cancelled`) и блоки содержимого `ToolText`/`ToolImage`/`ToolResource`. Зависимость проекта — только `SPLA.Domain` и BCL.

При этом логика адаптации одного HTTP `POST /mcp` к линейному протоколу `McpStdioServer` жила внутри `SPLA.Service`:

- `McpHttpFraming` (`PendingLineReader`, `CapturingWriter`, `IsFinalResponse`) — `internal` в `src/service/SPLA.Service/Hosting/McpHttpFraming.cs`;
- `SseWriter` и `HandleMcpAsync` — `private` в `SplaServiceHost.cs`;
- повторное использование того же фрейминга для `POST /hub/mcp` — в `RegistryEndpoints.HandleHubMcpAsync`.

Внешнее приложение (`NaCBORUIDesigner` на Windows и Android) встраивает библиотечный контур SPLA со своим `IToolHost` активной сессии устройства и на Windows в opt-in режиме выставляет этот `IToolHost` внешним агентам (`Antigravity`, `Codex`, `Claude Code`) по Streamable HTTP (`POST http://127.0.0.1:<port>/mcp`). Тянуть ради этого `SPLA.Service` с `Microsoft.AspNetCore.App`, `SPLA.Runtime` и `.spla`-инфраструктурой неприемлемо — в результате потребитель вынужденно держал стороннюю нативную C++ DLL (`NaWServer`) через P/Invoke с фиксированным буфером 64 КиБ и блокирующей синхронной обработкой.

Отдельно выявилось расхождение со спецификацией MCP Streamable HTTP: на JSON-RPC notification без `id` `SplaServiceHost` и `RegistryEndpoints` возвращали `204 No Content`, тогда как спецификация MCP Streamable HTTP требует `202 Accepted` (именно `202` уже ожидает собственный клиент `SPLA.Mcp.Client.HttpTransport`, а часть строгих внешних MCP-клиентов отклоняет `204` без `Content-Type`).

---

## 2. Принятые решения

| Решение | Обоснование |
|---|---|
| **Поднять HTTP-фрейминг в `SPLA.Mcp` как публичный `McpHttpHandler`** (`HandlePostAsync`, `TryParseRequest`, `AcceptsEventStream`, `McpHttpResult`) | `SPLA.Mcp` зависит только от `SPLA.Domain` и BCL. Общая точка входа принимает тело POST-запроса, признак `Accept: text/event-stream` и выходной `Stream` (либо callback `openEventStream` для хостов вроде ASP.NET Core, которым нужно выставить заголовки ответа до первого байта) |
| **Скрыть `PendingLineReader`, `CapturingWriter` и `SseWriter` внутри `McpHttpHandler`** | Вызывающий код не может случайно забыть удержать EOF до завершения `tools/call` и получить преждевременную отмену вызова. Поток прогресса (`SseWriter`) и проверка `IsFinalResponse` (включая корректное различие `id: null` и notification без поля `id`) живут в одном месте |
| **Возвращать `202 Accepted` на JSON-RPC notifications** (`McpHttpResultKind.Accepted`) | Соответствует спецификации MCP Streamable HTTP и `SPLA.Mcp.Client.HttpTransport`. В `McpHttpProxy` поддерживаются и `202`, и `204` для совместимости с прежними инстансами |
| **Добавить в `SPLA.Mcp` минималистичный opt-in loopback-сервер `McpHttpServer` на чистом `TcpListener`** | Позволяет любому встраивающему приложению поднять `POST http://127.0.0.1:<port>/mcp` одной строкой (`McpHttpServer.Start(toolHost)`), без `Microsoft.AspNetCore.App`, без `http.sys`/URL ACL, с эфемерным портом `0`, HTTP/1.1 keep-alive, chunked-запросами, `Expect: 100-continue`, потоковой выдачей SSE чанками и снятием 64 КиБ ограничения |
| **Базовые защиты на loopback в `McpHttpServer`**: проверка `Host` и `Origin` на loopback-адреса при привязке к loopback, опциональный `BearerToken`, `405 Allow: POST` на не-`POST` запросы к `/mcp`, отмена вызова инструмента при обрыве SSE-потока | Защищает локальный `IToolHost` от DNS-rebinding и межсайтовых запросов из браузера (`Origin`), отвечает `405` на probe `GET /mcp` / `DELETE /mcp` по спеке MCP, и не оставляет долгий вызов работать после отключения клиента |
| **Перевести `SplaServiceHost.HandleMcpAsync` и `RegistryEndpoints.HandleHubMcpAsync` на `McpHttpHandler`** и удалить `McpHttpFraming.cs` / внутренний `SseWriter` | Убирает дублирование фрейминга между сервисом и внешними хостами. Проверка `TryParseRequest` в `HandleMcpAsync` выполняется до `registry.Open(...)`, чтобы пустой probe (`SupportsMcpAsync`) по-прежнему не открывал рантайм |

---

## 3. Последствия

**Что стало можно.**

- Внешние .NET-приложения (десктоп, MAUI, консольные утилиты) поднимают полноценный Streamable HTTP `/mcp` поверх своего `IToolHost` одной ссылкой на лёгкий пакет `SPLA.Mcp`, без ASP.NET Core и без нативных P/Invoke-прослоек.
- Передача больших полезных нагрузок (> 64 КиБ) и живого прогресса по SSE работает в одном общем коде и для `SPLA.Service`, и для встраиваемых хостов.
- Все MCP-клиенты (`SPLA.Mcp.Client.HttpTransport`, `McpHttpProxy`, `Antigravity`, `Codex`, `Claude Code`) получают единое поведение по спецификации (`202 Accepted` на notifications, `405` на не-`POST` к `/mcp` в `McpHttpServer`, потоковый SSE без буферизации до конца вызова).

**Чем платим.**

- В `SPLA.Mcp` появляется небольшой собственный HTTP/1.1-разборщик поверх `TcpListener` (ограниченный задачей `/mcp`: `POST`, `Content-Length` и `Transfer-Encoding: chunked`, keep-alive, chunked SSE). Он не претендует на роль универсального HTTP-сервера общего назначения (нет TLS, HTTP/2, статики, маршрутизации произвольных контроллеров) и не должен разрастаться в сторону `Kestrel`.

---

## 4. Отвергнутые варианты

| Вариант | Почему нет |
|---|---|
| **`System.Net.HttpListener` для `McpHttpServer`** | На Windows опирается на `http.sys`: не умеет нативно связываться с эфемерным портом `0` (нужен отдельный проброс сокета с гонкой при освобождении порта), чувствителен к URL ACL и правам при регистрации префиксов, не даёт `CancellationToken` при обрыве клиента на длинном SSE и ведёт себя по-разному на не-Windows платформах |
| **Подключить `Microsoft.AspNetCore.App` (`Kestrel`) в `SPLA.Mcp`** | Тянет полный ASP.NET Core framework reference в лёгкую библиотеку, утяжеляет мобильные/десктопные MAUI-сборки и противоречит цели развязки от `SPLA.Service` |
| **Оставить HTTP-фрейминг только в `SPLA.Service` и советовать потребителям подключать `SPLA.Service`** | Привязывает внешний инструмент к `SPLA.Runtime`, `AgentRuntimeRegistry`, `ConnectionHub`, `InstanceLease`, `WebAssets` и модели `.spla`, которые встраивающему приложению с собственным `IToolHost` не нужны |
| **Оставить `204 No Content` для JSON-RPC notifications** | Расходится со спецификацией MCP Streamable HTTP (`202 Accepted`) и с ожиданием клиента `SPLA.Mcp.Client.HttpTransport`; строгие внешние SDK отвергают `204` без `Content-Type` |
