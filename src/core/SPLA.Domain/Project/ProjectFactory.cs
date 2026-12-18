using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SPLA.Domain.Settings;

namespace SPLA.Domain.Project;

/// <summary>
/// The one place a project comes into existence.
///
/// <para>Creation used to be spelled out four times — in <see cref="LocalProjectProvider.Create"/>,
/// in <c>ConfigLoader.ScaffoldIfNew</c>, in the desktop shell's "New Project…", and in the service's
/// project handler — and each knew a slightly different amount: one could not set a name, another
/// could not set a directory, none of them knew about profiles. Four spellings of "make a project"
/// is four answers to what a new project is allowed to do.</para>
/// </summary>
public static class ProjectFactory
{
    /// <summary>The manifest a project of this name in this directory would live in. Pure — callers
    /// use it to show the person the exact path before anything is written.</summary>
    public static string ManifestPathFor(string directory, string name)
        => Path.Combine(Path.GetFullPath(directory), SanitizeFileName(name) + ".spla");

    /// <summary>
    /// Creates a project in <paramref name="directory"/> and returns the manifest path.
    /// </summary>
    /// <param name="name">Display name; defaults to the directory's own name. Also names the file,
    /// after being made safe for one.</param>
    /// <param name="profile">What the new project may do. <see cref="ProjectProfile.Inherit"/> is not
    /// a project and is rejected here — the caller decides to run without one, it is not created.</param>
    /// <exception cref="InvalidOperationException">A manifest already exists in the directory.</exception>
    public static string Create(string directory, string? name, ProjectProfile profile)
    {
        var dir = Path.GetFullPath(directory);
        var projectName = string.IsNullOrWhiteSpace(name)
            ? new DirectoryInfo(dir).Name
            : name.Trim();

        var existing = Directory.Exists(dir) ? Directory.GetFiles(dir, "*.spla") : [];
        if (existing.Length > 0)
            throw new InvalidOperationException(
                $"{dir} already holds a project ({Path.GetFileName(existing[0])}). Open it instead of creating a second one.");

        return CreateAt(ManifestPathFor(dir, projectName), projectName, profile);
    }

    /// <summary>
    /// Creates a project at an exact manifest path. Separate from <see cref="Create"/> because a
    /// caller that already decided the file name (an import, a server area, a test) must not have it
    /// re-derived from the display name behind its back.
    /// </summary>
    public static string CreateAt(string manifestPath, string? name, ProjectProfile profile)
    {
        if (profile == ProjectProfile.Inherit)
            throw new ArgumentException(
                "The 'inherit' profile means running without a project — there is nothing to create.", nameof(profile));

        var full = Path.GetFullPath(manifestPath);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);

        var project = new SplaProject
        {
            Name = string.IsNullOrWhiteSpace(name) ? Path.GetFileNameWithoutExtension(full) : name.Trim(),
            Ignore = [.. ConfigLoader.DefaultIgnorePatterns]
        };
        Apply(project, profile);

        ConfigLoader.SaveProject(project, full);
        return full;
    }

    /// <summary>
    /// Writes a profile's meaning into a manifest as ordinary settings. Nothing records which profile
    /// was used, on purpose — see <see cref="ProjectProfile"/>.
    /// </summary>
    public static void Apply(SplaProject project, ProjectProfile profile)
    {
        switch (profile)
        {
            case ProjectProfile.Minimal:
                // Empty list — not a missing key, which means "everything" for compatibility with
                // manifests written before capabilities existed.
                project.Agent ??= new SplaAgentSection();
                project.Agent.Capabilities = [];
                // One wildcard entry instead of naming every plugin installed on this machine: the
                // manifest travels in git, and a list of today's plugins would be a snapshot of one
                // computer baked into a portable file. An explicit per-plugin entry still wins.
                project.Plugins ??= new Dictionary<string, SplaPluginSection>();
                project.Plugins[PluginWildcard] = new SplaPluginSection { Enabled = false };
                break;

            case ProjectProfile.Standard:
                // Deliberately writes nothing: "everything enabled" is what an absent key already
                // means, and spelling it out would freeze today's feature list into the manifest.
                break;

            case ProjectProfile.Inherit:
                throw new ArgumentException("The 'inherit' profile writes no manifest.", nameof(profile));
        }
    }

    /// <summary>The plugin id that stands for "every plugin without an entry of its own".</summary>
    public const string PluginWildcard = "*";

    /// <summary>Display name of the personal Scratchpad project used when no project is specified.</summary>
    public const string ScratchpadName = "Scratchpad";

    /// <summary>Path to the personal Scratchpad manifest under <c>~/.spla/scratchpad/scratchpad.spla</c>.</summary>
    public static string GetPersonalScratchpadPath(string? defaultsDir = null)
    {
        var root = string.IsNullOrWhiteSpace(defaultsDir)
            ? ConfigLoader.GetDefaultsDir()
            : Path.GetFullPath(defaultsDir);
        return Path.Combine(root, "scratchpad", "scratchpad.spla");
    }

    /// <summary>True when <paramref name="manifestPath"/> points to the personal Scratchpad manifest.</summary>
    public static bool IsPersonalScratchpad(string? manifestPath, string? defaultsDir = null)
    {
        if (string.IsNullOrWhiteSpace(manifestPath)) return false;
        try
        {
            return string.Equals(
                Path.GetFullPath(manifestPath),
                Path.GetFullPath(GetPersonalScratchpadPath(defaultsDir)),
                StringComparison.OrdinalIgnoreCase);
        }
        catch { return false; }
    }

    /// <summary>
    /// Ensures the personal Scratchpad manifest (<c>~/.spla/scratchpad/scratchpad.spla</c>) exists
    /// with deterministic quick-chat defaults and returns its path.
    /// </summary>
    public static string EnsurePersonalScratchpad(string? defaultsDir = null)
    {
        var path = GetPersonalScratchpadPath(defaultsDir);
        if (File.Exists(path))
        {
            try
            {
                var existing = ConfigLoader.LoadProjectRaw(path);
                var dirty = false;
                if (existing.Agent != null &&
                    string.Equals(existing.Agent.Mode, "Chat", StringComparison.OrdinalIgnoreCase))
                {
                    existing.Agent.Mode = "Research";
                    dirty = true;
                }

                existing.Plugins ??= new Dictionary<string, SplaPluginSection>(StringComparer.OrdinalIgnoreCase);
                if (!existing.Plugins.ContainsKey("pdf"))
                {
                    existing.Plugins["pdf"] = new SplaPluginSection { Enabled = true };
                    dirty = true;
                }

                if (dirty) ConfigLoader.SaveProject(existing, path);
            }
            catch
            {
                // Keep opening even if an older user edit is temporarily unparseable.
            }
            return path;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var project = new SplaProject
        {
            Name = ScratchpadName,
            Ignore = [.. ConfigLoader.DefaultIgnorePatterns],
            Agent = new SplaAgentSection
            {
                Mode = "Research",
                AgentsMd = "ignore",
                Capabilities = ["core.resources", "core.blobs", "core.memory", "core.web"]
            },
            Plugins = new Dictionary<string, SplaPluginSection>(StringComparer.OrdinalIgnoreCase)
            {
                [PluginWildcard] = new SplaPluginSection { Enabled = false },
                ["documents"] = new SplaPluginSection { Enabled = true },
                ["pdf"] = new SplaPluginSection { Enabled = true }
            }
        };
        ConfigLoader.SaveProject(project, path);
        return path;
    }

    /// <summary>
    /// Creates a new project in <paramref name="directory"/> with explicit wizard selections for
    /// capabilities, plugins, and optional default model id.
    /// </summary>
    public static string CreateConfigured(
        string directory,
        string? name,
        IReadOnlyList<string>? explicitCapabilities,
        IReadOnlyList<string>? enabledPlugins,
        string? defaultModelId)
    {
        if (string.IsNullOrWhiteSpace(directory))
            throw new ArgumentException("Project directory must not be empty.", nameof(directory));

        var dir = Path.GetFullPath(directory);
        var projectName = string.IsNullOrWhiteSpace(name)
            ? new DirectoryInfo(dir).Name
            : name.Trim();

        var existing = Directory.Exists(dir) ? Directory.GetFiles(dir, "*.spla") : [];
        if (existing.Length > 0)
            throw new InvalidOperationException(
                $"{dir} already holds a project ({Path.GetFileName(existing[0])}). Choose another folder or open the existing project.");

        var manifestPath = ManifestPathFor(dir, projectName);
        Directory.CreateDirectory(dir);

        var plugins = new Dictionary<string, SplaPluginSection>(StringComparer.OrdinalIgnoreCase)
        {
            [PluginWildcard] = new SplaPluginSection { Enabled = false }
        };
        if (enabledPlugins != null)
        {
            foreach (var pluginId in enabledPlugins)
            {
                if (string.IsNullOrWhiteSpace(pluginId)) continue;
                var id = pluginId.Trim();
                if (string.Equals(id, PluginWildcard, StringComparison.Ordinal)) continue;
                plugins[id] = new SplaPluginSection { Enabled = true };
            }
        }

        var agent = new SplaAgentSection
        {
            Capabilities = explicitCapabilities is null ? null : [.. explicitCapabilities],
            Model = string.IsNullOrWhiteSpace(defaultModelId) ? null : defaultModelId.Trim()
        };

        var project = new SplaProject
        {
            Name = projectName,
            Ignore = [.. ConfigLoader.DefaultIgnorePatterns],
            Agent = agent,
            Plugins = plugins
        };
        ConfigLoader.SaveProject(project, manifestPath);
        return manifestPath;
    }

    private static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(name.Trim().Select(c => invalid.Contains(c) ? '-' : c).ToArray()).Trim('.', ' ');
        return cleaned.Length == 0 ? "project" : cleaned;
    }
}
