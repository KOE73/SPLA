# Log — unreleased

The detailed record, appended to as work happens and grouped by date. Never reordered, never
rewritten — this is the working log, not a narrative. Frozen into `CHANGELOGS/<version>.md` on
release, then started empty again.

An entry earns its place if someone outside your own head would notice the change. Time spent is
not the test: an hour's fix that changes visible behaviour gets an entry, two days of refactoring
that changes nothing observable does not. See the changelog rules in `agents/release.md`.

Each entry is **a bold sentence saying what changed**, optionally followed by the detail. The bold
sentences are what `current-list.md` is built from, which is why they have to stand on their own.

> **Entries for `v0.2.8`** are frozen in
> [`CHANGELOGS/v0.2.8.md`](v0.2.8.md). Everything here is unreleased.

---

## 2026-11-18

**Publish cleanup now waits for SPLA processes to exit before removing the output folder.**
`PublishAll.ps1` stops `SPLA.UI.Avalonia` and `SPLA.CLI` processes from `.publish\work` and waits for exit before cleaning the publish directory.

## 2026-12-10

**Argument coercion now handles duplicate JSON keys without failing.**
`ArgumentCoercionStage` tolerates repeated keys in model-supplied JSON tool arguments instead of throwing during coercion.

## 2026-12-11

**Streamable HTTP MCP framing and a pure-BCL loopback HTTP server now live in `SPLA.Mcp`, and MCP HTTP notifications return `202 Accepted`.**
`McpHttpHandler` and `McpHttpServer` let embeddable .NET hosts serve `POST /mcp` over `IToolHost` without `Microsoft.AspNetCore.App`, while `SplaServiceHost` and `RegistryEndpoints` delegate to the shared handler.
