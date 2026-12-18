using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SPLA.Domain.Project;

namespace SPLA.Domain.Resources.Providers;

/// <summary>
/// The <c>attachment</c> scheme: user-attached documents and per-chat/per-project files stored in
/// <see cref="AttachmentStore"/> buckets (<c>chat-files/&lt;chatId&gt;</c> and <c>project-files</c>).
/// <para>Supports <c>attachment://chat/&lt;name&gt;</c>, <c>attachment://project/&lt;name&gt;</c>, and
/// shorthand <c>attachment://&lt;name&gt;</c> (which resolves chat scope first, then project scope).</para>
/// </summary>
public sealed class AttachmentResourceProvider
    : IResourceProvider, IResourceWriter, IResourceRemover
{
    private readonly Func<IProject> _project;
    private readonly Func<string?> _currentChatId;

    public AttachmentResourceProvider(Func<IProject> project, Func<string?> currentChatId)
    {
        _project = project ?? throw new ArgumentNullException(nameof(project));
        _currentChatId = currentChatId ?? throw new ArgumentNullException(nameof(currentChatId));
    }

    public string Scheme => "attachment";

    public string Summary =>
        "user-attached chat and project files (including <attachment ... mode=\"reference\" /> tags) — e.g. attachment://chat/scan.pdf, attachment://chat/report.csv, attachment://project/spec.docx";

    public Task<ResourceContent> ReadAsync(ResourceUri uri, CancellationToken ct = default)
    {
        var target = ResolveTarget(uri);
        if (target.Kind != TargetKind.File)
            throw new InvalidOperationException($"'{uri}' names a container, not a file — use resource_list to browse it.");

        var project = _project();
        var chatId = _currentChatId();

        if (target.Scope is { } explicitScope)
        {
            var hit = AttachmentStore.Read(project, explicitScope, chatId, target.FileName!);
            if (hit is null)
                throw new FileNotFoundException($"Attachment not found: '{AttachmentStore.BuildUri(explicitScope, target.FileName!)}'.");

            return Task.FromResult(new ResourceContent(hit.Value.Bytes, hit.Value.ContentType));
        }

        // Unscoped shorthand: prefer active chat, fall back to project scope.
        if (!string.IsNullOrWhiteSpace(chatId))
        {
            var chatHit = AttachmentStore.Read(project, AttachmentScope.Chat, chatId, target.FileName!);
            if (chatHit is not null)
                return Task.FromResult(new ResourceContent(chatHit.Value.Bytes, chatHit.Value.ContentType));
        }

        var projectHit = AttachmentStore.Read(project, AttachmentScope.Project, chatId: null, target.FileName!);
        if (projectHit is not null)
            return Task.FromResult(new ResourceContent(projectHit.Value.Bytes, projectHit.Value.ContentType));

        var hint = string.IsNullOrWhiteSpace(chatId)
            ? $"'{AttachmentStore.BuildUri(AttachmentScope.Project, target.FileName!)}'"
            : $"'{AttachmentStore.BuildUri(AttachmentScope.Chat, target.FileName!)}' or '{AttachmentStore.BuildUri(AttachmentScope.Project, target.FileName!)}'";
        throw new FileNotFoundException($"Attachment not found at {hint}.");
    }

    public Task<bool> ExistsAsync(ResourceUri uri, CancellationToken ct = default)
    {
        var target = ResolveTarget(uri);
        var project = _project();
        var chatId = _currentChatId();

        return target.Kind switch
        {
            TargetKind.Root => Task.FromResult(true),
            TargetKind.Scope => Task.FromResult(target.Scope == AttachmentScope.Project || !string.IsNullOrWhiteSpace(chatId)),
            TargetKind.File => Task.FromResult(target.Scope is { } s
                ? AttachmentStore.Exists(project, s, chatId, target.FileName!)
                : AttachmentStore.Exists(project, AttachmentScope.Chat, chatId, target.FileName!)
                  || AttachmentStore.Exists(project, AttachmentScope.Project, null, target.FileName!)),
            _ => Task.FromResult(false)
        };
    }

    public Task<IReadOnlyList<ResourceEntry>> ListAsync(ResourceUri uri, CancellationToken ct = default)
    {
        var target = ResolveTarget(uri);
        var project = _project();
        var chatId = _currentChatId();

        if (target.Kind == TargetKind.Root)
        {
            var roots = new List<ResourceEntry>();
            if (!string.IsNullOrWhiteSpace(chatId))
                roots.Add(new ResourceEntry("chat", IsContainer: true));
            roots.Add(new ResourceEntry("project", IsContainer: true));
            return Task.FromResult<IReadOnlyList<ResourceEntry>>(roots);
        }

        if (target.Kind == TargetKind.Scope)
        {
            var scope = target.Scope!.Value;
            if (scope == AttachmentScope.Chat && string.IsNullOrWhiteSpace(chatId))
                throw new InvalidOperationException("No active chat session for 'attachment://chat/' — list 'attachment://project/' instead.");

            var entries = AttachmentStore.List(project, scope, chatId)
                .Select(info => new ResourceEntry(info.Name, IsContainer: false, Size: info.Size))
                .ToList();
            return Task.FromResult<IReadOnlyList<ResourceEntry>>(entries);
        }

        throw new InvalidOperationException($"'{uri}' names an attachment file, not a container — list 'attachment://chat/' or 'attachment://project/'.");
    }

    public Task WriteAsync(ResourceUri uri, byte[] content, bool overwrite, CancellationToken ct = default)
    {
        var target = ResolveTarget(uri);
        if (target.Kind != TargetKind.File)
            throw new InvalidOperationException($"'{uri}' names a container — specify a file name, e.g. attachment://chat/output.csv.");

        var chatId = _currentChatId();
        var scope = target.Scope ?? (!string.IsNullOrWhiteSpace(chatId) ? AttachmentScope.Chat : AttachmentScope.Project);
        AttachmentStore.Write(_project(), scope, chatId, target.FileName!, content, overwrite);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(ResourceUri uri, CancellationToken ct = default)
    {
        var target = ResolveTarget(uri);
        if (target.Kind != TargetKind.File)
            throw new InvalidOperationException($"'{uri}' names a container — specify a file name to delete.");

        var project = _project();
        var chatId = _currentChatId();
        if (target.Scope is { } explicitScope)
        {
            if (!AttachmentStore.Delete(project, explicitScope, chatId, target.FileName!))
                throw new FileNotFoundException($"Attachment not found: '{AttachmentStore.BuildUri(explicitScope, target.FileName!)}'.");
            return Task.CompletedTask;
        }

        if (!string.IsNullOrWhiteSpace(chatId) && AttachmentStore.Delete(project, AttachmentScope.Chat, chatId, target.FileName!))
            return Task.CompletedTask;
        if (AttachmentStore.Delete(project, AttachmentScope.Project, null, target.FileName!))
            return Task.CompletedTask;

        throw new FileNotFoundException($"Attachment not found: '{target.FileName}'.");
    }

    private enum TargetKind { Root, Scope, File }
    private readonly record struct Target(TargetKind Kind, AttachmentScope? Scope, string? FileName);

    private static Target ResolveTarget(ResourceUri uri)
    {
        var auth = uri.Authority.Trim();
        var path = uri.Path.Trim('/');

        if (auth.Length == 0 && path.Length == 0)
            return new(TargetKind.Root, null, null);

        if (auth.Length > 0)
        {
            if (TryParseScope(auth, out var scope))
            {
                if (path.Length == 0)
                    return new(TargetKind.Scope, scope, null);
                EnsureFlatFile(path, uri);
                return new(TargetKind.File, scope, path);
            }

            if (path.Length > 0)
                throw new ArgumentException(
                    $"'{uri}' has an unrecognised scope '{auth}'. Use attachment://chat/<file>, attachment://project/<file>, or attachment://<file>.");

            return new(TargetKind.File, null, auth);
        }

        // Authority is empty (e.g. attachment:///chat/a.csv or attachment:///a.csv)
        var slash = path.IndexOf('/');
        if (slash < 0)
        {
            if (TryParseScope(path, out var scopeOnly))
                return new(TargetKind.Scope, scopeOnly, null);
            return new(TargetKind.File, null, path);
        }

        var first = path[..slash];
        var rest = path[(slash + 1)..];
        if (TryParseScope(first, out var scoped))
        {
            if (rest.Length == 0)
                return new(TargetKind.Scope, scoped, null);
            EnsureFlatFile(rest, uri);
            return new(TargetKind.File, scoped, rest);
        }

        throw new ArgumentException(
            $"Attachments are stored flat per scope ('chat' or 'project'), not in subdirectories: '{uri}'.");
    }

    private static bool TryParseScope(string segment, out AttachmentScope scope)
    {
        if (string.Equals(segment, "chat", StringComparison.OrdinalIgnoreCase))
        {
            scope = AttachmentScope.Chat;
            return true;
        }
        if (string.Equals(segment, "project", StringComparison.OrdinalIgnoreCase))
        {
            scope = AttachmentScope.Project;
            return true;
        }
        scope = default;
        return false;
    }

    private static void EnsureFlatFile(string fileSegment, ResourceUri uri)
    {
        if (fileSegment.Contains('/') || fileSegment.Contains('\\'))
            throw new ArgumentException(
                $"Attachments are stored flat under each scope without nested folders: '{uri}'.");
    }
}
