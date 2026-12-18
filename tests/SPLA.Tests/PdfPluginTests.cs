using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SkiaSharp;
using SPLA.Documents;
using SPLA.Domain.Agent;
using SPLA.Domain.Formats;
using SPLA.Domain.Models;
using SPLA.Domain.Project;
using SPLA.Domain.Resources;
using SPLA.Domain.Resources.Providers;
using SPLA.Domain.Settings;
using SPLA.MCP.Core.Interfaces;
using SPLA.MCP.Core.Plugins;
using SPLA.Plugins.Pdf;
using SPLA.Plugins.Pdf.Tools;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;
using Xunit;

namespace SPLA.Tests;

public sealed class PdfPluginTests
{
    private static byte[] MakePngBytes(int width, int height, SKColor fill)
    {
        using var bmp = new SKBitmap(width, height, SKColorType.Bgra8888, SKAlphaType.Opaque);
        using (var canvas = new SKCanvas(bmp))
        {
            canvas.Clear(SKColors.White);
            using var paint = new SKPaint { Color = fill };
            canvas.DrawRect(width / 6f, height / 6f, width * 2f / 3f, height * 2f / 3f, paint);
        }

        using var img = SKImage.FromBitmap(bmp);
        using var data = img.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private static byte[] BuildDigitalPlusScanPdf()
    {
        var builder = new PdfDocumentBuilder();
        builder.DocumentInformation.Title = "Mixed Invoice and Scan";
        builder.DocumentInformation.Author = "SPLA Test";

        var font = builder.AddStandard14Font(Standard14Font.Helvetica);

        var p1 = builder.AddPage(PageSize.A4);
        p1.AddText("Invoice INV-2026-042 dated 2026.12.18", 14, new PdfPoint(40, 780), font);
        p1.AddText("Total amount: 1250000 RUB", 12, new PdfPoint(40, 750), font);

        var p2 = builder.AddPage(PageSize.A4);
        var scanPng = MakePngBytes(240, 320, SKColors.DarkBlue);
        using (var pngStream = new MemoryStream(scanPng))
        {
            p2.AddPng(pngStream, new PdfRectangle(40, 120, 540, 720));
        }

        return builder.Build();
    }

    private static (ResolvedSettings Settings, ResourceRegistry Resources, IReadOnlyList<IMcpTool> Tools, AgentSession Session) SetupAttachmentEnv(
        string chatId, string fileName, byte[] pdfBytes)
    {
        var backend = new MemoryProjectBackend();
        var settings = new ResolvedSettings();
        settings.Project = new LocalProject(settings, backend);

        var resources = ResourceRegistry.For(settings);
        resources.Register(new AttachmentResourceProvider(() => settings.Project, () => chatId));
        var tools = new PdfPlugin().Initialize(settings).ToList();

        AttachmentStore.Write(settings.Project, AttachmentScope.Chat, chatId, fileName, pdfBytes);

        var session = new AgentSession(new KeyValueStore("s"), new MarkManager(), new SkillSession(), chatId: chatId);
        return (settings, resources, tools, session);
    }

    [Fact]
    public void SelfCheck_reports_ok_and_all_tools_declare_strict_project_read_contract()
    {
        var plugin = new PdfPlugin();
        var health = plugin.CheckHealth();
        Assert.Equal(PluginHealthStatus.Ok, health.Status);
        Assert.Null(health.Message);

        var settings = new ResolvedSettings();
        var tools = plugin.Initialize(settings).ToList();
        Assert.Equal(3, tools.Count);

        foreach (var tool in tools)
        {
            var def = tool.GetDefinition().Function;
            Assert.True(def.StrictSchema, $"{tool.Name} must enable StrictSchema");
            Assert.Equal(ToolScope.Project, def.Scope);
            Assert.Equal(ToolEffect.Read, def.Effect);
            Assert.Equal(ToolRisk.Low, def.Risk);
            Assert.False(string.IsNullOrWhiteSpace(def.Details));
        }
    }

    [Fact]
    public async Task Inspect_distinguishes_digital_text_pages_from_scanned_image_pages()
    {
        var pdfBytes = BuildDigitalPlusScanPdf();
        var (_, _, tools, session) = SetupAttachmentEnv("chat-pdf-1", "mixed.pdf", pdfBytes);
        using var _ = AgentSessionScope.Begin(session);

        var inspect = tools.Single(t => t.Name == "pdf_inspect");
        var result = await inspect.ExecuteAsync("""{"path":"attachment://chat/mixed.pdf"}""");

        Assert.Equal(ToolOutcome.Ok, result.Outcome);
        Assert.Contains("pages: 2", result.TextContent);
        Assert.Contains("1 scan, 1 text, 0 mixed, 0 empty", result.TextContent);
        Assert.Contains("title: Mixed Invoice and Scan", result.TextContent);
        Assert.Contains("page 1: text |", result.TextContent);
        Assert.Contains("page 2: scan |", result.TextContent);
        Assert.Contains("images=1", result.TextContent);
    }

    [Fact]
    public async Task ExtractText_reads_selected_pages_and_flags_scan_pages_without_text_layer()
    {
        var pdfBytes = BuildDigitalPlusScanPdf();
        var (_, _, tools, session) = SetupAttachmentEnv("chat-pdf-2", "mixed.pdf", pdfBytes);
        using var _ = AgentSessionScope.Begin(session);

        var extract = tools.Single(t => t.Name == "pdf_extract_text");

        var md = await extract.ExecuteAsync(
            """{"path":"attachment://chat/mixed.pdf","pages":null,"as":"markdown","output":null,"output_name":null}""");
        Assert.Equal(ToolOutcome.Ok, md.Outcome);
        Assert.Contains("Invoice INV-2026-042 dated 2026.12.18", md.TextContent);
        Assert.Contains("[Page 2: no text layer", md.TextContent);
        Assert.Contains("pdf_render_pages", md.TextContent);

        var pageTwoOnly = await extract.ExecuteAsync(
            """{"path":"attachment://chat/mixed.pdf","pages":"2","as":"json","output":null,"output_name":null}""");
        Assert.Equal(ToolOutcome.Ok, pageTwoOnly.Outcome);
        Assert.DoesNotContain("INV-2026-042", pageTwoOnly.TextContent);
        Assert.Contains("no text layer", pageTwoOnly.TextContent);
    }

    [Fact]
    public async Task RenderPages_renders_scan_page_to_bounded_png_blob_and_attaches_ToolImage()
    {
        var pdfBytes = BuildDigitalPlusScanPdf();
        var (_, _, tools, session) = SetupAttachmentEnv("chat-pdf-3", "mixed.pdf", pdfBytes);
        using var _ = AgentSessionScope.Begin(session);

        var render = tools.Single(t => t.Name == "pdf_render_pages");

        // Zero max_side under StrictSchema must fall back to DefaultMaxSidePx (1568), NOT clamp to 256.
        var defaultSized = await render.ExecuteAsync(
            """{"path":"attachment://chat/mixed.pdf","pages":"2","max_side":0,"keep":null}""");
        Assert.Equal(ToolOutcome.Ok, defaultSized.Outcome);
        Assert.Contains($"max_side={PdfPageRenderer.DefaultMaxSidePx} px", defaultSized.TextContent);
        var defaultImg = Assert.Single(defaultSized.Content.OfType<ToolImage>());
        Assert.Equal("image/png", defaultImg.MimeType);

        // Explicit max_side bound + pixel verification + blob storage verification.
        var bounded = await render.ExecuteAsync(
            """{"path":"attachment://chat/mixed.pdf","pages":"2","max_side":800,"keep":"pinned"}""");
        Assert.Equal(ToolOutcome.Ok, bounded.Outcome);
        Assert.Contains("blob:", bounded.TextContent);

        var toolImg = Assert.Single(bounded.Content.OfType<ToolImage>());
        Assert.Equal("image/png", toolImg.MimeType);
        Assert.Equal(ImageKeep.Pinned, toolImg.Keep);

        var pngBytes = Convert.FromBase64String(toolImg.Data);
        using var decoded = SKBitmap.Decode(pngBytes);
        Assert.NotNull(decoded);
        Assert.InRange(Math.Max(decoded!.Width, decoded.Height), 798, 800);

        // Center pixel of page 2 should reflect the DarkBlue scan rectangle rather than blank white.
        var centerPixel = decoded.GetPixel(decoded.Width / 2, decoded.Height / 2);
        Assert.True(centerPixel.Blue > centerPixel.Red + 40, $"Expected dark blue scan content, got {centerPixel}");

        // Stored in chat blob store as image/png under the reported handle.
        Assert.NotNull(toolImg.Label);
        var stored = session.Blobs.Get(toolImg.Label!);
        Assert.NotNull(stored);
        Assert.Equal("image/png", stored!.ContentType);
        Assert.Equal(pngBytes, stored.Bytes);

        // Invalid page range produces ToolOutcome.Failed with a clear boundary error.
        var outOfRange = await render.ExecuteAsync(
            """{"path":"attachment://chat/mixed.pdf","pages":"5","max_side":0,"keep":null}""");
        Assert.Equal(ToolOutcome.Failed, outOfRange.Outcome);
        Assert.Contains("out of range", outOfRange.TextContent);
    }

    [Fact]
    public async Task FormatConverterRegistry_projects_pdf_to_markdown_text_json_and_png()
    {
        var settings = new ResolvedSettings();
        new PdfPlugin().Initialize(settings);
        var registry = FormatConverterRegistry.For(settings);

        Assert.Equal(
            ["application/json", "image/png", "text/markdown", "text/plain"],
            registry.TargetsFor(DocumentContentTypes.Pdf).OrderBy(t => t, StringComparer.Ordinal));

        var pdfBytes = BuildDigitalPlusScanPdf();

        Assert.True(registry.TryResolve(DocumentContentTypes.Pdf, "text/markdown", out var mdConv, out _));
        var mdOut = await mdConv.ConvertAsync(new ResourceContent(pdfBytes, DocumentContentTypes.Pdf), null);
        Assert.Contains("Invoice INV-2026-042", Encoding.UTF8.GetString(mdOut.Bytes));

        Assert.True(registry.TryResolve(DocumentContentTypes.Pdf, "image/png", out var pngConv, out _));
        var pngOut = await pngConv.ConvertAsync(new ResourceContent(pdfBytes, DocumentContentTypes.Pdf), null);
        Assert.Equal("image/png", pngOut.ContentType);
        Assert.Equal((byte)0x89, pngOut.Bytes[0]);
        Assert.Equal((byte)0x50, pngOut.Bytes[1]);
    }

    [Fact]
    public async Task PluginAssemblyLoader_loads_pdf_plugin_with_native_pdfium_and_skia_in_isolated_context()
    {
        var repoRoot = FindRepoRoot();
        var configDir = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)).Parent!.Name; // Debug / Release
        var builtPluginDir = Path.Combine(
            repoRoot, "src", "apps", "SPLA.CLI", "bin", configDir, "net10.0", "plugins", "pdf");

        // Stage a temporary plugins root containing the self-contained pdf plugin folder so
        // PluginManager loads it in a fresh isolated PluginLoadContext just like SPLA.CLI/UI.
        var tempPluginsRoot = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), $"spla-pdf-alc-{Guid.NewGuid():N}")).FullName;
        var stagedPluginDir = Path.Combine(tempPluginsRoot, "pdf");

        try
        {
            Assert.True(Directory.Exists(builtPluginDir), $"Built plugin folder missing: {builtPluginDir}");
            CopyDirectory(builtPluginDir, stagedPluginDir);

            var settings = new ResolvedSettings();
            var manager = new PluginManager(settings);
            manager.LoadPlugins(tempPluginsRoot);

            Assert.Empty(manager.GetLoadErrors());
            var descriptor = Assert.Single(manager.GetPlugins());
            Assert.Equal("pdf", descriptor.Meta.Id);
            Assert.Equal(PluginEffectiveState.Enabled, descriptor.EffectiveState);

            var dynamicTools = manager.GetDynamicTools();
            Assert.Equal(3, dynamicTools.Count);

            var renderTool = dynamicTools.Single(t => t.Name == "pdf_render_pages");
            var backend = new MemoryProjectBackend();
            settings.Project = new LocalProject(settings, backend);
            var session = new AgentSession(new KeyValueStore("alc"), new MarkManager(), new SkillSession(), chatId: "chat-alc");
            AttachmentStore.Write(settings.Project, AttachmentScope.Chat, "chat-alc", "alc.pdf", BuildDigitalPlusScanPdf());
            ResourceRegistry.For(settings).Register(new AttachmentResourceProvider(() => settings.Project, () => "chat-alc"));
            using var _ = AgentSessionScope.Begin(session);

            var rendered = await renderTool.ExecuteAsync(
                """{"path":"attachment://chat/alc.pdf","pages":"1","max_side":400,"keep":null}""");
            Assert.Equal(ToolOutcome.Ok, rendered.Outcome);
            var img = Assert.Single(rendered.Content.OfType<ToolImage>());
            Assert.Equal("image/png", img.MimeType);
        }
        finally
        {
            try { Directory.Delete(tempPluginsRoot, recursive: true); } catch { }
        }
    }

    private static void CopyDirectory(string sourceDir, string destinationDir)
    {
        Directory.CreateDirectory(destinationDir);
        foreach (var file in Directory.EnumerateFiles(sourceDir))
            File.Copy(file, Path.Combine(destinationDir, Path.GetFileName(file)), overwrite: true);
        foreach (var sub in Directory.EnumerateDirectories(sourceDir))
            CopyDirectory(sub, Path.Combine(destinationDir, Path.GetFileName(sub)));
    }

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "SPLA.slnx")))
            directory = directory.Parent;

        return directory?.FullName ?? throw new DirectoryNotFoundException("Could not locate SPLA.slnx.");
    }
}
