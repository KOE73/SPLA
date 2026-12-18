using System.Text.RegularExpressions;
using SPLA.Domain.Project;

namespace SPLA.Runtime;

/// <summary>
/// Sidecar storage for chat image attachments. Images live in the project's
/// <c>chat-images</c> bucket, one subfolder per chat; the chat YAML keeps only filenames, so the
/// (potentially large) binary never bloats the chat file or its frequent re-saves. Both the writer
/// (<see cref="ChatRuntime"/>) and the reader (the host's <c>/chat-image</c> endpoint) resolve paths
/// through here so the convention lives in one place.
/// </summary>
public static class ChatImages
{
    // Only simple names — guards the serving endpoint against path traversal.
    private static readonly Regex SafeName = new("^[A-Za-z0-9._-]+$", RegexOptions.Compiled);

    private static IBucket Bucket(IProject project, string chatId)
        => project.GetBucket($"chat-images/{chatId}");

    public static string Dir(IProject project, string chatId)
        => Path.Combine(
            project.GetBucket("chat-images").MapToHostDirectory()
                ?? throw new InvalidOperationException("Chat images need a disk-backed project backend."),
            chatId);

    /// <summary>The public URL the client uses to fetch a stored image.</summary>
    public static string Url(string chatId, string fileName) => $"/chat-image/{chatId}/{fileName}";

    /// <summary>Writes a data URL (data:image/png;base64,…) to a fresh sidecar entry and returns its filename.
    /// Returns null if the input is not a recognisable image data URL.</summary>
    public static string? WriteDataUrl(IProject project, string chatId, string dataUrl)
    {
        if (!SafeName.IsMatch(chatId)) return null;

        var m = Regex.Match(dataUrl, @"^data:image/(?<ext>[a-zA-Z0-9.+-]+);base64,(?<data>.+)$", RegexOptions.Singleline);
        if (!m.Success) return null;

        var ext = m.Groups["ext"].Value.ToLowerInvariant() switch
        {
            "jpeg" => "jpg",
            "svg+xml" => "svg",
            var e => Regex.Replace(e, "[^a-z0-9]", "")
        };
        byte[] bytes;
        try { bytes = Convert.FromBase64String(m.Groups["data"].Value); }
        catch { return null; }

        var fileName = $"{Guid.NewGuid():N}.{(string.IsNullOrEmpty(ext) ? "bin" : ext)}";
        Bucket(project, chatId).WriteBytes(fileName, bytes);
        return fileName;
    }

    /// <summary>
    /// Reads a stored image back as the data URL a model is sent, or null when it is missing or
    /// unreadable. This is what makes a reopened chat continue like one that was never closed: the
    /// live message holds the picture itself, not the <see cref="Url"/> a browser fetches — that
    /// address means nothing to a provider on the other side of the internet.
    /// </summary>
    public static string? ReadDataUrl(IProject project, string chatId, string fileName)
    {
        var bytes = ReadBytes(project, chatId, fileName);
        if (bytes is null) return null;
        return $"data:{ContentType(fileName)};base64,{Convert.ToBase64String(bytes)}";
    }

    /// <summary>Reads a stored image's raw bytes from the project's bucket, or null if the name is unsafe / missing.</summary>
    public static byte[]? ReadBytes(IProject project, string chatId, string fileName)
    {
        if (!SafeName.IsMatch(chatId) || !SafeName.IsMatch(fileName)) return null;
        try { return Bucket(project, chatId).ReadBytes(fileName); }
        catch { return null; }
    }

    /// <summary>Resolves a stored image to its full path, or null if the name is unsafe / missing.</summary>
    public static string? Resolve(IProject project, string chatId, string fileName)
    {
        if (!SafeName.IsMatch(chatId) || !SafeName.IsMatch(fileName)) return null;
        var full = Path.Combine(Dir(project, chatId), fileName);
        return File.Exists(full) ? full : null;
    }

    public static string ContentType(string fileName) => Path.GetExtension(fileName).ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".gif" => "image/gif",
        ".webp" => "image/webp",
        ".svg" => "image/svg+xml",
        ".bmp" => "image/bmp",
        _ => "application/octet-stream"
    };
}
