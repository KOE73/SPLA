using System;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using SPLA.Platform;

namespace SPLA.UI.Avalonia.Helpers;

/// <summary>
/// Bridges events from the hosted web client to the native Avalonia chrome via
/// <c>window.chrome.webview.postMessage</c>:
/// <list type="bullet">
/// <item><c>{ kind: "appearance", theme, density }</c> — applied through
/// <see cref="App.ChangeTheme"/>/<see cref="App.ChangeDensity"/> so the whole app follows one
/// appearance event.</item>
/// <item><c>{ kind: "lang", lang }</c> — the UI language chosen in the web client, applied to the
/// native chrome through <see cref="Localization"/>.</item>
/// <item><c>{ kind: "project", projectName }</c> — the web client's in-page project focus changed
/// (see web/src/state/project.ts). Without this the OS window title/taskbar thumbnail stayed on
/// whatever project the process started with even after the sidebar's ProjectPicker switched focus
/// to a different one — confusing next to the native title-bar picker, which spawns a whole new
/// window (and so gets a correct title "for free"). <paramref name="onProjectChanged"/> lets the
/// specific window that owns this browser update its own <c>Title</c>; optional because only
/// <see cref="MainWindow"/> has a meaningful title to update — <see cref="SurfaceWindow"/> frames
/// (debug/settings/wire) don't call this.</item>
/// </list>
/// </summary>
public static class WebViewBridge
{
    public static void Attach(NativeWebView browser, Action<string?>? onProjectChanged = null, Window? hostWindow = null)
    {
        browser.WebMessageReceived += (_, e) => Handle(browser, e.Body, onProjectChanged, hostWindow);
    }

    private static void Handle(
        NativeWebView browser, string? message, Action<string?>? onProjectChanged, Window? hostWindow)
    {
        if (string.IsNullOrWhiteSpace(message)) return;

        string? theme = null, density = null, kind = null, projectName = null;
        string? surface = null, query = null, title = null, projectId = null, lang = null;
        try
        {
            using var doc = JsonDocument.Parse(message);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return;
            if (root.TryGetProperty("kind", out var k)) kind = k.GetString();
            if (root.TryGetProperty("theme", out var t)) theme = t.GetString();
            if (root.TryGetProperty("density", out var d)) density = d.GetString();
            if (root.TryGetProperty("projectName", out var p)) projectName = p.GetString();
            if (root.TryGetProperty("surface", out var s)) surface = s.GetString();
            if (root.TryGetProperty("query", out var q)) query = q.GetString();
            if (root.TryGetProperty("title", out var w)) title = w.GetString();
            if (root.TryGetProperty("projectId", out var pi)) projectId = pi.GetString();
            if (root.TryGetProperty("lang", out var l)) lang = l.GetString();
        }
        catch { return; }   // not our message — ignore

        // The post may arrive off the UI thread; both branches touch UI-thread-affine state.
        switch (kind)
        {
            case "appearance":
                Dispatcher.UIThread.Post(() =>
                {
                    if (!string.IsNullOrWhiteSpace(theme)) App.ChangeTheme(theme!);
                    if (!string.IsNullOrWhiteSpace(density)) App.ChangeDensity(density!);
                });
                break;

            // Which language the web client is showing. The frame has no settings UI of its own —
            // the person picks the language once, inside the window, and the chrome follows.
            case "lang":
                Dispatcher.UIThread.Post(() => Localization.SetLanguage(lang));
                break;

            case "project":
                Dispatcher.UIThread.Post(() => onProjectChanged?.Invoke(projectName));
                break;

            // Web dock's "detach panel" inside the embedded shell: WebView2 can't host dockview's
            // window.open popouts, so the web side asks for a real OS window running the surface
            // solo (e.g. surface=terminal&host=x — a detached SSH terminal).
            case "openWindow" when !string.IsNullOrWhiteSpace(surface):
                Dispatcher.UIThread.Post(() => new SurfaceWindow(surface!, title, query).Show());
                break;

            // The agent this window was talking to has gone and the person asked for it back. Only
            // the shell can do this — a browser tab can wait for a service to return but never start
            // one — which is why the web client only offers the button when it is embedded.
            case "restartService":
                Dispatcher.UIThread.Post(() => _ = App.RestartServiceAsync());
                break;

            // The hub surface's "Open" button: the web client already asked the hub to focus a live
            // window over plain HTTP and only reaches here when that failed (none exists, or none
            // answered). Spawning the actual process is the one part a browser tab could never do —
            // only the shell that hosts this webview can, which is why the hub only posts this when
            // it is embedded (see web/src/surfaces/Hub.vue).
            case "openProject" when !string.IsNullOrWhiteSpace(projectId):
                Dispatcher.UIThread.Post(() =>
                {
                    var (exe, args) = SelfInvocationLauncher.Resolve("SPLA.UI.Avalonia.exe");
                    var psi = new ProcessStartInfo { FileName = exe, UseShellExecute = false };
                    foreach (var a in args) psi.ArgumentList.Add(a);
                    psi.ArgumentList.Add(projectId!);
                    Process.Start(psi);
                });
                break;

            case "closeWindow" when hostWindow is not null:
                Dispatcher.UIThread.Post(() => hostWindow.Close());
                break;

            case "pickFolder" when hostWindow?.StorageProvider is { } storage:
                Dispatcher.UIThread.Post(async () =>
                {
                    try
                    {
                        var folders = await storage.OpenFolderPickerAsync(new FolderPickerOpenOptions
                        {
                            Title = "Choose project folder",
                            AllowMultiple = false
                        });
                        var dir = folders.FirstOrDefault()?.TryGetLocalPath();
                        var json = JsonSerializer.Serialize(dir);
                        await browser.InvokeScript($"window.splaOnFolderPicked && window.splaOnFolderPicked({json})");
                    }
                    catch { /* picker cancelled or window closing */ }
                });
                break;
        }
    }
}
