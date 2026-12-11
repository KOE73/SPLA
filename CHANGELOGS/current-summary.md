# Summary — unreleased

<!-- covers: 2026-12-11 -->

The prose account of the current cycle: what changed and why it matters, organised by theme rather
than by date. Rewritten from scratch before each push — never appended to. On release it is frozen
into `CHANGELOGS/<version>.md` and this file starts empty again.

The `covers:` marker above records the latest `current-log.md` date this text accounts
for. CI warns on pushes to `work` when the log reaches a later date. The release workflow
publishes the versioned release notes written in the release commit.

---

`SPLA.Mcp` now exposes the Streamable HTTP `POST /mcp` framing (`McpHttpHandler`) and a pure-BCL loopback HTTP server (`McpHttpServer`) over `IToolHost` without depending on `Microsoft.AspNetCore.App`, while `SplaServiceHost` and `RegistryEndpoints` delegate to the shared handler and return `202 Accepted` on JSON-RPC notifications. The embeddable engine libraries (closed 9-package graph) are also configured for NuGet packaging via `Directory.Build.props` and `PackNuGet.ps1`, alongside fixes for publish cleanup and duplicate JSON keys in tool argument coercion.
