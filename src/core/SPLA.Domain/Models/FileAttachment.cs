namespace SPLA.Domain.Models;

/// <summary>
/// How a user-attached non-image file is presented to the model on the wire: either inlined directly
/// inside the message body as an <c>&lt;attachment&gt;</c> block (for small UTF-8 text files) or
/// passed as a lightweight <c>attachment://</c> reference that tools read on demand.
/// </summary>
public enum FileAttachmentMode
{
    Inline,
    Reference
}

/// <summary>
/// Arbitrary file attached to a user message. Always stored in the chat's attachment bucket so its
/// bytes remain available via <c>attachment://chat/&lt;chatId&gt;/&lt;name&gt;</c> regardless of
/// whether <see cref="Mode"/> also inlines its text into the prompt.
/// </summary>
public sealed record FileAttachment(
    string Name,
    string Uri,
    string ContentType,
    long Size,
    FileAttachmentMode Mode,
    string? InlineText = null);
