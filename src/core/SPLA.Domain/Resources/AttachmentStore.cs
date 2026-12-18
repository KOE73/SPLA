using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SPLA.Domain.Project;

namespace SPLA.Domain.Resources;

public enum AttachmentScope
{
    Chat,
    Project
}

public sealed record AttachmentInfo(
    string Name,
    AttachmentScope Scope,
    string Uri,
    long Size,
    string ContentType);

/// <summary>
/// Bucket-backed storage for user- and agent-supplied attachments (<c>attachment://</c>).
/// Works identically over <see cref="FileBucket"/> (local/server disk) and <see cref="MemoryBucket"/>
/// (in-memory/no-project), without exposing raw filesystem paths.
/// </summary>
public static class AttachmentStore
{
    public const string ChatBucketPrefix = "chat-files";
    public const string ProjectBucketName = "project-files";

    private static readonly HashSet<char> InvalidChars = [.. Path.GetInvalidFileNameChars()];

    public static IBucket BucketFor(IProject project, AttachmentScope scope, string? chatId)
    {
        ArgumentNullException.ThrowIfNull(project);
        if (scope == AttachmentScope.Project)
            return project.GetBucket(ProjectBucketName);

        var safeChat = ValidateChatId(chatId);
        return project.GetBucket($"{ChatBucketPrefix}/{safeChat}");
    }

    public static string ValidateChatId(string? chatId)
    {
        if (string.IsNullOrWhiteSpace(chatId))
            throw new InvalidOperationException("No active chat session for 'attachment://chat/...' — address 'attachment://project/...' instead.");

        var trimmed = chatId.Trim();
        if (trimmed is "." or ".." ||
            trimmed.Contains('/') ||
            trimmed.Contains('\\') ||
            trimmed.Contains("..", StringComparison.Ordinal) ||
            trimmed.Contains(':'))
        {
            throw new ArgumentException($"Invalid chat id '{chatId}'.", nameof(chatId));
        }

        return trimmed;
    }

    public static string SanitizeFileName(string? rawName)
    {
        if (string.IsNullOrWhiteSpace(rawName))
            throw new ArgumentException("Attachment file name must not be empty.", nameof(rawName));

        var name = rawName.Trim();
        var lastSlash = name.LastIndexOfAny(['/', '\\']);
        if (lastSlash >= 0) name = name[(lastSlash + 1)..];
        name = name.Trim();

        if (name.Length == 0 || name is "." or "..")
            throw new ArgumentException($"Invalid attachment file name '{rawName}'.", nameof(rawName));

        Span<char> chars = stackalloc char[name.Length];
        for (var i = 0; i < name.Length; i++)
        {
            var c = name[i];
            chars[i] = InvalidChars.Contains(c) || c < 0x20 || c == ':' ? '_' : c;
        }

        var safe = new string(chars).Trim();
        if (safe.Length == 0 || safe is "." or "..")
            throw new ArgumentException($"Invalid attachment file name '{rawName}'.", nameof(rawName));

        return safe;
    }

    public static string BuildUri(AttachmentScope scope, string fileName)
        => $"attachment://{(scope == AttachmentScope.Chat ? "chat" : "project")}/{SanitizeFileName(fileName)}";

    public static IReadOnlyList<AttachmentInfo> List(IProject project, AttachmentScope scope, string? chatId = null)
    {
        if (scope == AttachmentScope.Chat && string.IsNullOrWhiteSpace(chatId))
            return [];

        var bucket = BucketFor(project, scope, chatId);
        var items = new List<AttachmentInfo>();
        foreach (var key in bucket.ListKeys().OrderBy(k => k, StringComparer.OrdinalIgnoreCase))
        {
            var size = bucket.GetSize(key) ?? 0;
            var contentType = ContentTypes.FromFileName(key) ?? ContentTypes.Unknown;
            items.Add(new AttachmentInfo(key, scope, BuildUri(scope, key), size, contentType));
        }
        return items;
    }

    public static bool Exists(IProject project, AttachmentScope scope, string? chatId, string fileName)
    {
        if (scope == AttachmentScope.Chat && string.IsNullOrWhiteSpace(chatId))
            return false;

        var safeName = SanitizeFileName(fileName);
        return BucketFor(project, scope, chatId).Exists(safeName);
    }

    public static (byte[] Bytes, string ContentType, string SafeName)? Read(
        IProject project, AttachmentScope scope, string? chatId, string fileName)
    {
        var safeName = SanitizeFileName(fileName);
        var bytes = BucketFor(project, scope, chatId).ReadBytes(safeName);
        if (bytes is null) return null;

        var contentType = ContentTypes.Resolve(declared: null, bytes, safeName, isText: false);
        return (bytes, contentType, safeName);
    }

    public static AttachmentInfo Write(
        IProject project,
        AttachmentScope scope,
        string? chatId,
        string fileName,
        byte[] content,
        bool overwrite = true)
    {
        ArgumentNullException.ThrowIfNull(content);
        var safeName = SanitizeFileName(fileName);
        var bucket = BucketFor(project, scope, chatId);
        if (!overwrite && bucket.Exists(safeName))
            throw new InvalidOperationException(
                $"'{BuildUri(scope, safeName)}' already exists and overwrite was not requested — create-only means refuse, not replace.");

        bucket.WriteBytes(safeName, content);
        var contentType = ContentTypes.Resolve(declared: null, content, safeName, isText: false);
        return new AttachmentInfo(safeName, scope, BuildUri(scope, safeName), content.LongLength, contentType);
    }

    public static bool Delete(IProject project, AttachmentScope scope, string? chatId, string fileName)
    {
        var safeName = SanitizeFileName(fileName);
        var bucket = BucketFor(project, scope, chatId);
        if (!bucket.Exists(safeName)) return false;
        bucket.Delete(safeName);
        return true;
    }
}
