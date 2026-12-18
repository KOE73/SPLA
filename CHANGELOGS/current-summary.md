# Summary — unreleased

<!-- covers: 2026-12-18 -->

The prose account of the current cycle: what changed and why it matters, organised by theme rather
than by date. Rewritten from scratch before each push — never appended to. On release it is frozen
into `CHANGELOGS/<version>.md` and this file starts empty again.

The `covers:` marker above records the latest `current-log.md` date this text accounts
for. CI warns on pushes to `work` when the log reaches a later date. The release workflow
publishes the versioned release notes written in the release commit.

---

**Attachments, Documents & PDF:** `IBucket` (`FileBucket`, `MemoryBucket`) and `attachment://` (`AttachmentStore` + `AttachmentResourceProvider` for `chat` and `project` scopes) allow arbitrary user files—including UTF-16 BOM and Windows-1251 text documents—to be uploaded via the composer, pasted/dropped onto explicit inline or reference zones, managed in the **Documents** dock panel, and read cleanly by tools. The new `SPLA.Plugins.Pdf` (`id: pdf`) adds deterministic PDF inspection (`pdf_inspect`), text-layer extraction (`pdf_extract_text`), full-page rasterization (`pdf_render_pages`), and `application/pdf` projections (`text/markdown`, `text/plain`, `application/json`, `image/png`), while system and tool prompts explicitly document `<attachment ... mode="reference" />` reading and PDF text/image projections.

**Personal Scratchpad, Cross-Project Hub & New Project Wizard:** Opening the desktop app without a `.spla` project now resolves deterministically to a personal Scratchpad (`~/.spla/scratchpad/scratchpad.spla`, defaulting to `Research` mode with automatic migration from legacy `Chat` manifests, `ToolModeFilter` allowing `Read` in `Research`, and plugin/toolset prompts suppressed in `Chat` mode). The Hub UI adds a cross-project **Workspace** view (**Tree** and **By Status** chat lists over `/registry/client-ws`), new-project creation moves cleanly to a 4-step wizard from Tray and Hub, and typing, pasting, clicking `+`, or dropping files with no active chat automatically opens a chat and preserves the draft/attachments.

**Settings UI Polish, Localization & Embedding Docs:** Added `color-scheme` and `.pl-web-settings` dark/light baselines, redesigned Android and Geometry plugin settings into aligned cards, refined SQL/SSH/OneC panels, grouped built-in `core.*` capabilities into five semantic categories, added localized plugin descriptions across Settings and the wizard, and introduced the dedicated bilingual `docs/embedding/` integration guide suite (`README`, `readme_tiers`, `readme_scenarios`, `readme_prompts_and_api`).
