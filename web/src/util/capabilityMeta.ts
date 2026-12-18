import { t } from "../i18n";

export interface BuiltinCapabilityMeta {
  groupId: string;
  groupTitle: string;
  title: string;
  order: number;
}

export interface BuiltinGroupDef {
  id: string;
  title: string;
}

export const BUILTIN_GROUPS: BuiltinGroupDef[] = [
  { id: "files_data", title: "Files, resources & data" },
  { id: "system_web", title: "System & web" },
  { id: "memory_context", title: "Memory & context" },
  { id: "skills_toolsets", title: "Skills & tool sets" },
  { id: "orchestration", title: "Agent behavior & orchestration" },
  { id: "other", title: "Other" },
];

const METADATA: Record<string, BuiltinCapabilityMeta> = {
  "core.files":            { groupId: "files_data",      groupTitle: "Files, resources & data",        title: "Workspace files",            order: 10 },
  "core.resources":        { groupId: "files_data",      groupTitle: "Files, resources & data",        title: "URI resources (scheme://)",  order: 20 },
  "core.blobs":            { groupId: "files_data",      groupTitle: "Files, resources & data",        title: "Working-memory blobs",       order: 30 },

  "core.shell":            { groupId: "system_web",      groupTitle: "System & web",                   title: "Shell & commands",           order: 10 },
  "core.web":              { groupId: "system_web",      groupTitle: "System & web",                   title: "Web fetch",                  order: 20 },

  "core.memory":           { groupId: "memory_context",  groupTitle: "Memory & context",               title: "Key-value memory",           order: 10 },
  "core.checkpoints":      { groupId: "memory_context",  groupTitle: "Memory & context",               title: "Context checkpoints",        order: 20 },

  "core.skills":           { groupId: "skills_toolsets", groupTitle: "Skills & tool sets",             title: "Skills",                     order: 10 },
  "core.toolsets":         { groupId: "skills_toolsets", groupTitle: "Skills & tool sets",             title: "On-demand tool sets",        order: 20 },

  "core.workspace":        { groupId: "orchestration",   groupTitle: "Agent behavior & orchestration", title: "Project context & time",     order: 10 },
  "core.discipline":       { groupId: "orchestration",   groupTitle: "Agent behavior & orchestration", title: "Base agent discipline",      order: 20 },
  "core.clarify":          { groupId: "orchestration",   groupTitle: "Agent behavior & orchestration", title: "Clarifying questions",       order: 30 },
  "core.spawn":            { groupId: "orchestration",   groupTitle: "Agent behavior & orchestration", title: "Sub-agents",                 order: 40 },
  "core.correspond":       { groupId: "orchestration",   groupTitle: "Agent behavior & orchestration", title: "Role correspondence",        order: 50 },
  "core.background_tasks": { groupId: "orchestration",   groupTitle: "Agent behavior & orchestration", title: "Background tasks",           order: 60 },
};

export function builtinTitleFor(id: string): string {
  const m = METADATA[id];
  return m ? t(m.title) : id;
}

export function groupBuiltinCapabilities<T extends { id: string }>(
  items: readonly T[],
): { id: string; title: string; items: T[] }[] {
  const buckets = new Map<string, T[]>();
  for (const g of BUILTIN_GROUPS) buckets.set(g.id, []);

  for (const item of items) {
    const groupId = METADATA[item.id]?.groupId ?? "other";
    const list = buckets.get(groupId) ?? buckets.get("other")!;
    list.push(item);
  }

  return BUILTIN_GROUPS
    .map(g => {
      const groupItems = (buckets.get(g.id) ?? []).slice().sort((a, b) => {
        const oa = METADATA[a.id]?.order ?? 999;
        const ob = METADATA[b.id]?.order ?? 999;
        return oa !== ob ? oa - ob : a.id.localeCompare(b.id);
      });
      return { id: g.id, title: t(g.title), items: groupItems };
    })
    .filter(g => g.items.length > 0);
}
