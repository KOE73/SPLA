using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using SPLA.Domain.Context;
using SPLA.Domain.Models;
using SPLA.Domain.Project;
using SPLA.Domain.Resources;
using SPLA.Domain.Settings;
using SPLA.LLM;
using SPLA.LLM.OpenAiCompat;
using SPLA.Runtime;
using SPLA.Service;
using SPLA.Service.Contracts;
using Xunit;

namespace SPLA.Tests;

public sealed class ChatFileAttachmentTests
{
    [Fact]
    public void BuildWireMessageContent_formats_inline_and_reference_attachments()
    {
        var msg = new ChatMessage
        {
            Role = ChatRole.User,
            Content = "Inspect both files",
            Files =
            [
                new FileAttachment("data.csv", "attachment://chat/data.csv", "text/csv", 12, FileAttachmentMode.Inline, "a,b\n1,2"),
                new FileAttachment("Sales.rdl", "attachment://chat/Sales.rdl", "application/xml", 2048, FileAttachmentMode.Reference)
            ]
        };

        var wire = Assert.IsType<string>(OpenAiCompatibleClient.BuildWireMessageContent(msg));
        Assert.Contains("<attachment name=\"data.csv\" uri=\"attachment://chat/data.csv\" type=\"text/csv\" size=\"12\">\na,b\n1,2\n</attachment>", wire);
        Assert.Contains("<attachment name=\"Sales.rdl\" uri=\"attachment://chat/Sales.rdl\" type=\"application/xml\" size=\"2048\" mode=\"reference\" />", wire);
        Assert.EndsWith("Inspect both files", wire);
    }

    [Fact]
    public void BuildWireMessageContent_combines_attachments_and_images_into_multimodal_parts()
    {
        var msg = new ChatMessage
        {
            Role = ChatRole.User,
            Content = "",
            Files = [new FileAttachment("report.rdl", "attachment://chat/report.rdl", "application/xml", 50, FileAttachmentMode.Reference)],
            Images = [new ImageAttachment("data:image/png;base64,AAAA", "chart.png")]
        };

        var parts = Assert.IsType<object[]>(OpenAiCompatibleClient.BuildWireMessageContent(msg));
        Assert.Equal(3, parts.Length); // image label + image_url + effective text
        var textPart = Assert.IsType<Dictionary<string, object?>>(parts[2]);
        Assert.Equal("text", textPart["type"]);
        Assert.Contains("attachment://chat/report.rdl", Assert.IsType<string>(textPart["text"]));
    }

    [Fact]
    public void ContextAssembler_and_Conversation_keep_file_only_user_messages()
    {
        var msg = new ChatMessage
        {
            Role = ChatRole.User,
            Content = "",
            Files = [new FileAttachment("note.txt", "attachment://chat/note.txt", "text/plain", 4, FileAttachmentMode.Inline, "test")]
        };

        Assert.True(ContextAssembler.ShouldSend(msg));
        Assert.True(Conversation.ShouldPersist(msg));
    }

    [Fact]
    public void ChatRuntime_stores_incoming_files_immediately_and_rehydrates_after_reload()
    {
        var workspace = Path.Combine(Path.GetTempPath(), $"spla-chatfiles-{Guid.NewGuid():N}");
        Directory.CreateDirectory(workspace);
        try
        {
            var manifest = ProjectFactory.Create(workspace, "ChatFilesTest", ProjectProfile.Minimal);
            var settings = ConfigLoader.LoadAndResolve(manifest);
            var project = settings.Project;
            using var runtime = new AgentRuntime(settings, NullLoggerFactory.Instance);
            var session = runtime.ChatManager.CreateNewChat("Files");

            string chatId;
            using (var chat = new ChatRuntime(runtime, session))
            {
                chatId = chat.ChatId;
                var csvBytes = new UTF8Encoding(true).GetBytes("col1,col2\r\n1,2"); // with BOM
                var binBytes = new byte[] { 0x50, 0x4B, 0x03, 0x04, 0x00, 0xFF };
                var (live, stored) = chat.StoreIncomingFiles(
                [
                    new IncomingFileAttachment("report.csv", csvBytes, "text/csv", FileAttachmentMode.Inline),
                    new IncomingFileAttachment("archive.bin", binBytes, null, FileAttachmentMode.Inline) // binary forces Reference
                ]);

                Assert.Equal(2, live.Count);
                Assert.Equal(FileAttachmentMode.Inline, live[0].Mode);
                Assert.Equal("col1,col2\r\n1,2", live[0].InlineText);
                Assert.Equal("attachment://chat/report.csv", live[0].Uri);

                Assert.Equal(FileAttachmentMode.Reference, live[1].Mode);
                Assert.Null(live[1].InlineText);

                // Readable via AttachmentStore right away (before any turn ends).
                var readBack = AttachmentStore.Read(project, AttachmentScope.Chat, chatId, "report.csv");
                Assert.NotNull(readBack);
                Assert.Equal(csvBytes, readBack!.Value.Bytes);

                session.Messages.Add(new ChatSessionMessage
                {
                    Role = "user",
                    Content = "",
                    Files = stored
                });
                var sessionDtos = session.SnapshotMessages();
                Assert.Contains(sessionDtos, d => d.Files is { Count: 2 } && d.Files[0].Url == $"/attachment/chat/{chatId}/report.csv");
            }

            // Reopen from persisted ChatSession + sidecar bucket, re-save, and check snapshot.
            using (var reopened = new ChatRuntime(runtime, session.Clone()))
            {
                var hydrated = Assert.Single(reopened.Messages, m => m.Role == ChatRole.User);
                Assert.NotNull(hydrated.Files);
                Assert.Equal(2, hydrated.Files!.Count);
                Assert.Equal(FileAttachmentMode.Inline, hydrated.Files[0].Mode);
                Assert.Equal("col1,col2\r\n1,2", hydrated.Files[0].InlineText);
                Assert.Equal(FileAttachmentMode.Reference, hydrated.Files[1].Mode);

                var dtos = reopened.SnapshotMessages();
                Assert.Contains(dtos, d => d.Files is { Count: 2 } && d.Files[0].Url == $"/attachment/chat/{chatId}/report.csv");
                reopened.Save();

                // Delete inline sidecar file and reload -> graceful degradation to Reference.
                AttachmentStore.Delete(project, AttachmentScope.Chat, chatId, "report.csv");
                using var degraded = new ChatRuntime(runtime, session.Clone());
                var hydratedMissing = Assert.Single(degraded.Messages, m => m.Role == ChatRole.User);
                Assert.Equal(FileAttachmentMode.Reference, hydratedMissing.Files![0].Mode);
                Assert.Null(hydratedMissing.Files[0].InlineText);
            }
        }
        finally
        {
            try { Directory.Delete(workspace, recursive: true); } catch { /* best effort */ }
        }
    }
}
