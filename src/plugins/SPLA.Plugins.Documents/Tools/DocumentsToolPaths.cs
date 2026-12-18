using SPLA.Domain.Host;
using SPLA.Domain.Resources;
using SPLA.MCP.Core.Tools;

namespace SPLA.Plugins.Documents.Tools;

/// <summary>
/// How this plugin's tools reach a file: through the workspace, a <c>blob:</c> handle, or a
/// registered resource URI (<c>attachment://</c>, etc.), never through <see cref="System.IO"/> on a
/// path the model supplied.
///
/// <para>Two shapes are needed because the two halves of the plugin consume differently. Reading a
/// document or inspecting/reading a spreadsheet needs BYTES, which the workspace, blob store, and
/// resource registry all give directly. Appending to a local workbook needs a HOST PATH (when in the
/// workspace) because ClosedXML edits a real file in place, whereas resource URIs read-modify-write
/// through <see cref="IResourceWriter"/>.</para>
/// </summary>
internal static class DocumentsToolPaths
{
    public static bool IsResourceUri(string? path)
        => !string.IsNullOrWhiteSpace(path) && path.Contains("://", StringComparison.Ordinal);

    public static bool IsNonHostSource(string? path)
        => DataChannel.IsHandle(path) || IsResourceUri(path);

    public static string FileNameOfUri(ResourceUri uri)
    {
        var tail = uri.Path.Length > 0 ? uri.Path : uri.Authority;
        var name = Path.GetFileName(tail.TrimEnd('/'));
        return string.IsNullOrWhiteSpace(name) ? uri.ToString() : name;
    }

    public static Task<(bool Ok, byte[] Bytes, string Name, string? Error)> TryReadAsync(
        string? path, CancellationToken ct)
        => TryReadAsync(path, resources: null, ct).ContinueWith(
            t => (t.Result.Ok, t.Result.Bytes, t.Result.Name, t.Result.Error),
            ct,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);

    /// <summary>File bytes and optional MIME type from a workspace path, a <c>blob:</c> handle, or
    /// a registered resource URI (<c>attachment://</c>, etc.). Returns false with a caller-fixable message.</summary>
    public static async Task<(bool Ok, byte[] Bytes, string Name, string? ContentType, string? Error)> TryReadAsync(
        string? path, ResourceRegistry? resources, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(path))
            return (false, [], string.Empty, null, "Missing 'path'.");

        if (DataChannel.IsHandle(path))
        {
            if (!DataChannel.ResolveBytes(path, out var stored, out var blobError))
                return (false, [], path, null, blobError);

            var contentType = SPLA.Domain.Agent.AgentSessionScope.Current?.Blobs.Get(path)?.ContentType;
            return (true, stored, path, contentType, null);
        }

        if (IsResourceUri(path))
        {
            if (resources is null)
                return (false, [], path, null, $"Cannot resolve resource URI '{path}': no resource registry is configured.");
            if (!resources.TryResolve(path, out var provider, out var uri, out var resolveError))
                return (false, [], path, null, resolveError);

            try
            {
                var content = await provider.ReadAsync(uri, ct);
                return (true, content.Bytes ?? [], FileNameOfUri(uri), content.ContentType, null);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex) { return (false, [], path, null, ex.Message); }
        }

        var workspace = HostServices.Sandbox.Workspace;
        if (!workspace.FileExists(path))
            return (false, [], path, null, $"File not found: {path}");

        var bytes = await workspace.ReadAllBytesAsync(path, ct);
        return (true, bytes, Path.GetFileName(path), null, null);
    }

    /// <summary>A real path on the machine for a workspace path, or a refusal.</summary>
    /// <param name="mustExist">False for an append that may create the file — the path still has to
    /// map, but the file does not have to be there yet.</param>
    public static bool TryHostPath(string? path, bool mustExist, out string hostPath, out string? error)
    {
        hostPath = string.Empty;
        error = null;

        if (string.IsNullOrWhiteSpace(path))
        {
            error = "Missing 'path'.";
            return false;
        }

        var workspace = HostServices.Sandbox.Workspace;
        if (mustExist && !workspace.FileExists(path))
        {
            error = $"File not found: {path}";
            return false;
        }

        var mapped = workspace.MapPathToHost(path);
        if (string.IsNullOrWhiteSpace(mapped))
        {
            error = $"'{path}' is outside this workspace, or the workspace does not expose real paths. " +
                    "Spreadsheet tools need a real file to open.";
            return false;
        }

        hostPath = mapped;
        return true;
    }
}
