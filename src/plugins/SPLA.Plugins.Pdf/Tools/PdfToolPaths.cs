using System.Text.Json;
using SPLA.Domain.Agent;
using SPLA.Domain.Host;
using SPLA.Domain.Resources;
using SPLA.MCP.Core.Json;
using SPLA.MCP.Core.Tools;

namespace SPLA.Plugins.Pdf.Tools;

/// <summary>
/// Resolves a PDF byte payload from a workspace path, a <c>blob:</c> handle, or a registered
/// resource URI (<c>attachment://</c>, etc.) through the runtime's sandboxed providers.
/// </summary>
internal static class PdfToolPaths
{
    public static bool IsResourceUri(string? path)
        => !string.IsNullOrWhiteSpace(path) && path.Contains("://", StringComparison.Ordinal);

    public static string? CleanOptionalString(JsonElement root, string name)
    {
        var value = ToolJson.GetStringTrimmed(root, name);
        return value is null || value.Equals("null", StringComparison.OrdinalIgnoreCase) ? null : value;
    }

    public static string FileNameOfUri(ResourceUri uri)
    {
        var tail = uri.Path.Length > 0 ? uri.Path : uri.Authority;
        var name = Path.GetFileName(tail.TrimEnd('/'));
        return string.IsNullOrWhiteSpace(name) ? uri.ToString() : name;
    }

    public static async Task<(bool Ok, byte[] Bytes, string Name, string? ContentType, string? Error)> TryReadAsync(
        string? path, ResourceRegistry? resources, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(path))
            return (false, [], string.Empty, null, "Missing 'path'.");

        if (DataChannel.IsHandle(path))
        {
            if (!DataChannel.ResolveBytes(path, out var stored, out var blobError))
                return (false, [], path, null, blobError);

            var contentType = AgentSessionScope.Current?.Blobs.Get(path)?.ContentType;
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
                var content = await provider.ReadAsync(uri, ct).ConfigureAwait(false);
                return (true, content.Bytes ?? [], FileNameOfUri(uri), content.ContentType, null);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex) { return (false, [], path, null, ex.Message); }
        }

        var workspace = HostServices.Sandbox.Workspace;
        if (!workspace.FileExists(path))
            return (false, [], path, null, $"File not found: {path}");

        var bytes = await workspace.ReadAllBytesAsync(path, ct).ConfigureAwait(false);
        return (true, bytes, Path.GetFileName(path), null, null);
    }
}
