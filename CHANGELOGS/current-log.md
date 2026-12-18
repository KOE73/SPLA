# Log — unreleased

The detailed record, appended to as work happens and grouped by date. Never reordered, never
rewritten — this is the working log, not a narrative. Frozen into `CHANGELOGS/<version>.md` on
release, then started empty again.

An entry earns its place if someone outside your own head would notice the change. Time spent is
not the test: an hour's fix that changes visible behaviour gets an entry, two days of refactoring
that changes nothing observable does not. See the changelog rules in `agents/release.md`.

Each entry is **a bold sentence saying what changed**, optionally followed by the detail. The bold
sentences are what `current-list.md` is built from, which is why they have to stand on their own.

> **Entries for `v0.2.9`** are frozen in
> [`CHANGELOGS/v0.2.9.md`](v0.2.9.md). Everything here is unreleased.

---

## 2026-12-18

- **Attachment URI scheme and binary bucket storage.** `IBucket` (`FileBucket`, `MemoryBucket`) and `ChatImages` now support raw binary read/write/size operations cleanly on both disk-backed and in-memory projects. Added `attachment://` (`AttachmentStore` + `AttachmentResourceProvider` for `attachment://chat/<file>` and `attachment://project/<file>`), expanded `ContentTypes` and `BuiltInConverters` for `.rdl`/`.xml`, `.tsv`, and OOXML documents, and added `attachment://` / `blob:` support across `document_extract`, `spreadsheet_inspect`, `spreadsheet_read_rows`, and `spreadsheet_append_rows`.
- **Arbitrary chat file attachments, dual drop zones, and Documents panel.** The chat composer `+` button now accepts any file type, provides explicit dual drag-and-drop zones (*inline into message* vs *as document `attachment://`*), and lets text attachments toggle between inline `<attachment>` prompt blocks and `attachment://` references. Uploaded files persist under chat/project buckets immediately before Turn 1 starts, render on user bubbles with HTTP download links, and can be managed from the new **Documents** dock panel.
- **Personal Scratchpad default and Cross-Project Hub Workspace.** Starting the desktop shell without a `.spla` project now opens a deterministic personal Scratchpad (`~/.spla/scratchpad/scratchpad.spla`) instead of guessing from the working directory, with an in-memory token-usage fallback when no disk bucket exists. The Hub UI gains a **Workspace** view with a unified cross-project **Tree** and **By Status** (`Waiting` / `Working` / `Recent`) chat sidebar (including sleeping projects off disk and live status pushes) connected over a new Hub `/registry/client-ws` WebSocket proxy.
- **4-step New Project Wizard (Tray and Hub only).** Removed project creation from single-project windows (`MainWindow` menu and `ProjectPicker`), leaving it in the tray and Hub UI via a deterministic 4-step wizard (*Name & Folder* → *Built-in Tools* all on by default → *Plugins* all off by default → *Default Model* via `agent.model`). Creating from the tray opens the project in a separate window; creating from the Hub opens it directly inside the Hub workspace.
