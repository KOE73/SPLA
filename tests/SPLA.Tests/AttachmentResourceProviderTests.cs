using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ClosedXML.Excel;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using SPLA.Documents;
using SPLA.Domain.Agent;
using SPLA.Domain.Formats;
using SPLA.Domain.Models;
using SPLA.Domain.Project;
using SPLA.Domain.Resources;
using SPLA.Domain.Resources.Providers;
using SPLA.Domain.Settings;
using SPLA.MCP.Core.Formats;
using SPLA.MCP.Core.Tools.Resources;
using SPLA.Plugins.Documents;
using SPLA.Plugins.Documents.Docx;
using SPLA.Plugins.Documents.Tools;
using Xunit;

namespace SPLA.Tests;

public sealed class AttachmentResourceProviderTests
{
    private static byte[] MakeDocx(string heading, string paragraph)
    {
        using var stream = new MemoryStream();
        using (var doc = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document, true))
        {
            var main = doc.AddMainDocumentPart();
            main.Document = new Document(new Body(
                new Paragraph(
                    new ParagraphProperties(new ParagraphStyleId { Val = "Heading1" }),
                    new Run(new Text(heading))),
                new Paragraph(new Run(new Text(paragraph)))));
        }
        return stream.ToArray();
    }

    private static byte[] MakeXlsx(string sheetName, string[] headers, string[][] rows)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet(sheetName);
        for (var c = 0; c < headers.Length; c++)
            ws.Cell(1, c + 1).Value = headers[c];
        for (var r = 0; r < rows.Length; r++)
            for (var c = 0; c < rows[r].Length; c++)
                ws.Cell(r + 2, c + 1).Value = rows[r][c];
        using var stream = new MemoryStream();
        wb.SaveAs(stream);
        return stream.ToArray();
    }

    [Fact]
    public void MemoryBucket_and_FileBucket_roundtrip_binary_and_size()
    {
        var payload = new byte[] { 0x00, 0x01, 0x89, 0x50, 0xFF, 0x42 };

        var mem = new MemoryBucket("attachments");
        mem.WriteBytes("a.bin", payload);
        Assert.True(mem.Exists("a.bin"));
        Assert.Equal(payload.LongLength, mem.GetSize("a.bin"));
        Assert.Equal(payload, mem.ReadBytes("a.bin"));

        var tempDir = Path.Combine(Path.GetTempPath(), $"spla-bucket-{Guid.NewGuid():N}");
        try
        {
            var file = new FileBucket("attachments", tempDir);
            file.WriteBytes("a.bin", payload);
            Assert.True(file.Exists("a.bin"));
            Assert.Equal(payload.LongLength, file.GetSize("a.bin"));
            Assert.Equal(payload, file.ReadBytes("a.bin"));
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch { /* best effort */ }
        }
    }

    [Fact]
    public void ContentTypes_resolve_rdl_csv_and_ooxml_zip_packages()
    {
        Assert.Equal("application/xml", ContentTypes.Resolve(null, Encoding.UTF8.GetBytes("<Report />"), "Sales.rdl", isText: false));
        Assert.Equal("text/csv", ContentTypes.Resolve(null, Encoding.UTF8.GetBytes("a,b\n1,2"), "data.csv", isText: false));
        Assert.Equal(DocumentContentTypes.Docx, ContentTypes.Resolve(null, MakeDocx("Title", "Body"), "spec.docx", isText: false));
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ContentTypes.Resolve(null, MakeXlsx("S1", ["A"], [["1"]]), "reg.xlsx", isText: false));
    }

    [Fact]
    public async Task AttachmentResourceProvider_works_over_MemoryProjectBackend_including_shorthand_and_conversions()
    {
        var backend = new MemoryProjectBackend();
        var settings = new ResolvedSettings();
        settings.Project = new LocalProject(settings, backend);

        var resources = ResourceRegistry.For(settings);
        var converters = FormatConverterRegistry.For(settings);
        BuiltInConverters.RegisterInto(converters);
        new DocumentsPlugin().Initialize(settings);

        string? activeChatId = "chat-1";
        resources.Register(new AttachmentResourceProvider(() => settings.Project, () => activeChatId));

        var session = new AgentSession(new KeyValueStore("s"), new MarkManager(), new SkillSession(), chatId: activeChatId);
        using var _ = AgentSessionScope.Begin(session);

        var docxBytes = MakeDocx("Monthly Report", "All systems nominal.");
        var rdlBytes = Encoding.UTF8.GetBytes("<Report><Name>Sales</Name></Report>");
        AttachmentStore.Write(settings.Project, AttachmentScope.Chat, activeChatId, "report.docx", docxBytes);
        AttachmentStore.Write(settings.Project, AttachmentScope.Project, null, "Sales.rdl", rdlBytes);

        // List roots and containers via resource_list
        var listRoot = await new ResourceListTool(resources).ExecuteAsync("""{"uri":"attachment://"}""");
        Assert.Equal(ToolOutcome.Ok, listRoot.Outcome);
        Assert.Contains("chat/", listRoot.TextContent);
        Assert.Contains("project/", listRoot.TextContent);

        var listChat = await new ResourceListTool(resources).ExecuteAsync("""{"uri":"attachment://chat/"}""");
        Assert.Equal(ToolOutcome.Ok, listChat.Outcome);
        Assert.Contains("report.docx", listChat.TextContent);

        // Read .docx via resource_read as markdown (proves ZIP-sniffing does not hide OOXML MIME)
        var readDocx = await new ResourceReadTool(resources, converters)
            .ExecuteAsync("""{"uri":"attachment://chat/report.docx","as":"text/markdown","output":"context","output_name":null,"keep":null}""");
        Assert.Equal(ToolOutcome.Ok, readDocx.Outcome);
        Assert.Contains("# Monthly Report", readDocx.TextContent);
        Assert.Contains("All systems nominal.", readDocx.TextContent);

        // Unscoped shorthand falls back to project scope for Sales.rdl and works with as='text/plain'
        var readRdl = await new ResourceReadTool(resources, converters)
            .ExecuteAsync("""{"uri":"attachment://Sales.rdl","as":"text/plain","output":"context","output_name":null,"keep":null}""");
        Assert.Equal(ToolOutcome.Ok, readRdl.Outcome);
        Assert.Contains("<Name>Sales</Name>", readRdl.TextContent);

        // Write & delete via resource tools
        var writeResult = await new ResourceWriteTool(resources)
            .ExecuteAsync("""{"uri":"attachment://chat/notes.txt","content":"hello","overwrite":true}""");
        Assert.Equal(ToolOutcome.Ok, writeResult.Outcome);
        Assert.True(AttachmentStore.Exists(settings.Project, AttachmentScope.Chat, activeChatId, "notes.txt"));

        var delResult = await new ResourceDeleteTool(resources)
            .ExecuteAsync("""{"uri":"attachment://chat/notes.txt"}""");
        Assert.Equal(ToolOutcome.Ok, delResult.Outcome);
        Assert.False(AttachmentStore.Exists(settings.Project, AttachmentScope.Chat, activeChatId, "notes.txt"));
    }

    [Fact]
    public async Task Documents_plugin_tools_read_and_append_attachments_over_MemoryProjectBackend()
    {
        var backend = new MemoryProjectBackend();
        var settings = new ResolvedSettings();
        settings.Project = new LocalProject(settings, backend);

        var resources = ResourceRegistry.For(settings);
        string? activeChatId = "chat-2";
        resources.Register(new AttachmentResourceProvider(() => settings.Project, () => activeChatId));
        var tools = new DocumentsPlugin().Initialize(settings).ToDictionary(t => t.Name, t => t);

        var session = new AgentSession(new KeyValueStore("s"), new MarkManager(), new SkillSession(), chatId: activeChatId);
        using var _ = AgentSessionScope.Begin(session);

        // CSV attachment
        AttachmentStore.Write(settings.Project, AttachmentScope.Chat, activeChatId, "orders.csv",
            Encoding.UTF8.GetBytes("Date;Company;Amount\n2026-12-01;Acme;500\n"));

        var inspectCsv = await tools["spreadsheet_inspect"].ExecuteAsync("""{"path":"attachment://chat/orders.csv"}""");
        Assert.Equal(ToolOutcome.Ok, inspectCsv.Outcome);
        Assert.Contains("Date, Company, Amount", inspectCsv.TextContent);

        var appendCsv = await tools["spreadsheet_append_rows"].ExecuteAsync(
            """{"path":"attachment://chat/orders.csv","rows":[{"Date":"2026-12-02","Company":"Beta","Amount":750}]}""");
        Assert.Equal(ToolOutcome.Ok, appendCsv.Outcome);

        var readCsv = await tools["spreadsheet_read_rows"].ExecuteAsync("""{"path":"attachment://chat/orders.csv"}""");
        Assert.Equal(ToolOutcome.Ok, readCsv.Outcome);
        Assert.Contains("Beta", readCsv.TextContent);
        Assert.Contains("750", readCsv.TextContent);

        // XLSX attachment
        AttachmentStore.Write(settings.Project, AttachmentScope.Project, null, "registry.xlsx",
            MakeXlsx("Requests", ["Date", "Amount"], [["2026-12-01", "100"]]));

        var inspectXlsx = await tools["spreadsheet_inspect"].ExecuteAsync("""{"path":"attachment://project/registry.xlsx"}""");
        Assert.Equal(ToolOutcome.Ok, inspectXlsx.Outcome);
        Assert.Contains("Requests", inspectXlsx.TextContent);

        var appendXlsx = await tools["spreadsheet_append_rows"].ExecuteAsync(
            """{"path":"attachment://project/registry.xlsx","sheet":"Requests","rows":[{"Date":"2026-12-03","Amount":250}]}""");
        Assert.Equal(ToolOutcome.Ok, appendXlsx.Outcome);

        var readXlsx = await tools["spreadsheet_read_rows"].ExecuteAsync(
            """{"path":"attachment://project/registry.xlsx","sheet":"Requests"}""");
        Assert.Equal(ToolOutcome.Ok, readXlsx.Outcome);
        Assert.Contains("250", readXlsx.TextContent);

        // DOCX attachment via document_extract
        AttachmentStore.Write(settings.Project, AttachmentScope.Chat, activeChatId, "memo.docx",
            MakeDocx("Memo", "Please update registry."));
        var extractDocx = await tools["document_extract"].ExecuteAsync("""{"path":"attachment://chat/memo.docx"}""");
        Assert.Equal(ToolOutcome.Ok, extractDocx.Outcome);
        Assert.Contains("# Memo", extractDocx.TextContent);
    }
}
