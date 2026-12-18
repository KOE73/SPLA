using SPLA.Domain.Resources;
using SPLA.Runtime;
using SPLA.Service.Contracts;

namespace SPLA.Service;

/// <summary>
/// Manages chat-scoped and project-scoped <c>attachment://</c> documents (list, upload, delete)
/// for the Documents dock panel and any client that pre-stages files before referencing them.
/// </summary>
internal sealed class AttachmentHandlers : IMessageHandler
{
    public IEnumerable<string> HandledTypes =>
    [
        MessageTypes.AttachmentsList,
        MessageTypes.AttachmentsPut,
        MessageTypes.AttachmentsDelete,
    ];

    public Task HandleAsync(RequestContext ctx) => ctx.Env.Type switch
    {
        MessageTypes.AttachmentsList   => ListAsync(ctx),
        MessageTypes.AttachmentsPut    => PutAsync(ctx),
        MessageTypes.AttachmentsDelete => DeleteAsync(ctx),
        _ => Task.CompletedTask
    };

    private static Task ListAsync(RequestContext ctx)
    {
        var (entry, _) = ctx.Session.Resolve(ctx.Env);
        var p = ctx.Payload<AttachmentsListPayload>();
        var chatId = p?.ChatId ?? ctx.Env.ChatId;
        var scope = p?.Scope?.Trim().ToLowerInvariant();
        var includeChat = scope is null or "" or "all" or "chat";
        var includeProject = scope is null or "" or "all" or "project";

        return ctx.Reply(MessageTypes.AttachmentsResult, BuildResult(
            entry.Runtime,
            includeChat ? chatId : null,
            includeProject));
    }

    private static Task PutAsync(RequestContext ctx)
    {
        var (entry, _) = ctx.Session.Resolve(ctx.Env);
        var p = ctx.Payload<AttachmentsPutPayload>();
        var chatId = p?.ChatId ?? ctx.Env.ChatId;
        if (p == null || string.IsNullOrWhiteSpace(p.Name))
            return ReplyError(ctx, entry.Runtime, chatId, "Attachment name is required.");

        var scope = ParseScope(p.Scope);
        if (scope == AttachmentScope.Chat && string.IsNullOrWhiteSpace(chatId))
            return ReplyError(ctx, entry.Runtime, chatId, "chatId is required for chat-scoped attachments.");

        byte[] bytes;
        try
        {
            bytes = string.IsNullOrEmpty(p.ContentBase64)
                ? []
                : Convert.FromBase64String(p.ContentBase64);
        }
        catch (FormatException)
        {
            return ReplyError(ctx, entry.Runtime, chatId, "Attachment content must be valid base64.");
        }

        AttachmentStore.Write(entry.Runtime.Settings.Project, scope, chatId, p.Name, bytes, overwrite: true);
        return ctx.Reply(MessageTypes.AttachmentsResult, BuildResult(entry.Runtime, chatId, includeProject: true));
    }

    private static Task DeleteAsync(RequestContext ctx)
    {
        var (entry, _) = ctx.Session.Resolve(ctx.Env);
        var p = ctx.Payload<AttachmentsDeletePayload>();
        var chatId = p?.ChatId ?? ctx.Env.ChatId;
        if (p == null || string.IsNullOrWhiteSpace(p.File))
            return ReplyError(ctx, entry.Runtime, chatId, "Attachment file name is required.");

        var scope = ParseScope(p.Scope);
        if (scope == AttachmentScope.Chat && string.IsNullOrWhiteSpace(chatId))
            return ReplyError(ctx, entry.Runtime, chatId, "chatId is required for chat-scoped attachments.");

        AttachmentStore.Delete(entry.Runtime.Settings.Project, scope, chatId, p.File);
        return ctx.Reply(MessageTypes.AttachmentsResult, BuildResult(entry.Runtime, chatId, includeProject: true));
    }

    private static Task ReplyError(RequestContext ctx, AgentRuntime runtime, string? chatId, string error)
    {
        var result = BuildResult(runtime, chatId, includeProject: true);
        result.Error = error;
        return ctx.Reply(MessageTypes.AttachmentsResult, result);
    }

    private static AttachmentScope ParseScope(string? scope)
        => string.Equals(scope, "project", StringComparison.OrdinalIgnoreCase)
            ? AttachmentScope.Project
            : AttachmentScope.Chat;

    private static AttachmentsResultPayload BuildResult(AgentRuntime runtime, string? chatId, bool includeProject)
    {
        var project = runtime.Settings.Project;
        var chatItems = string.IsNullOrWhiteSpace(chatId)
            ? []
            : AttachmentStore.List(project, AttachmentScope.Chat, chatId)
                .Select(e => ToItemDto(e, chatId))
                .ToList();
        var projectItems = includeProject
            ? AttachmentStore.List(project, AttachmentScope.Project, null)
                .Select(e => ToItemDto(e, null))
                .ToList()
            : [];

        return new AttachmentsResultPayload
        {
            Chat = chatItems,
            Project = projectItems
        };
    }

    private static AttachmentItemDto ToItemDto(AttachmentInfo e, string? chatId) => new()
    {
        Scope = e.Scope == AttachmentScope.Project ? "project" : "chat",
        ChatId = e.Scope == AttachmentScope.Project ? null : chatId,
        File = e.Name,
        Name = e.Name,
        Uri = e.Uri,
        ContentType = e.ContentType,
        Size = e.Size,
        Url = RuntimeProjections.AttachmentDownloadUrl(e.Scope, chatId, e.Name)
    };
}
