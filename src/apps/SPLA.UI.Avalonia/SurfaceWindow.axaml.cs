using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace SPLA.UI.Avalonia;

/// <summary>
/// A standalone OS window hosting one web <em>surface</em> (e.g. <c>debug</c>, <c>memory</c>) over the
/// shared embedded service: <c>&lt;serviceUrl&gt;/?surface=&lt;name&gt;</c>. This is how the multi-window
/// "tear off panels into the corners" capability survives the move to a single web renderer — Avalonia
/// provides the frame, the web client provides the content. Same agent, same renderer, many windows.
/// </summary>
public partial class SurfaceWindow : Window
{
    private string _surface = "debug";
    private string? _query;
    private string? _url;
    private string? _baseUrl;

    public SurfaceWindow()
    {
        InitializeComponent();
        Helpers.Localization.Track(this);
        Opened += OnOpened;
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.F12) Helpers.WebViewDevTools.TryOpen(Browser);
        };
    }

    /// <param name="query">Extra pre-encoded query params for the surface (e.g. "host=x&amp;project=y"),
    /// used by tear-offs that need context — an SSH terminal's host, the focused project.</param>
    /// <param name="baseUrl">Which host serves the surface. Defaults to this process's agent service,
    /// which is right for every surface that shows a project. The hub surface is the exception and the
    /// reason this exists: it is served by the registry hub, and the tray shell that opens it holds no
    /// project and never starts a service at all.</param>
    public SurfaceWindow(
        string surface, string? title = null, string? query = null, string? baseUrl = null,
        double? width = null, double? height = null)
        : this()
    {
        _surface = surface;
        _query = query;
        _baseUrl = baseUrl;
        if (width is > 0) Width = width.Value;
        if (height is > 0) Height = height.Value;
        var label = title ?? surface;
        Title = "SPLA — " + label;
        TitleText.Text = "— " + label;
    }

    private async void OnOpened(object? sender, EventArgs e)
    {
        try
        {
            Helpers.WebViewBridge.Attach(Browser, hostWindow: this);
            Helpers.WebViewDpiSync.Track(this, Browser);
            var baseUrl = _baseUrl ?? await App.ServiceUrlAsync();
            _url = baseUrl.TrimEnd('/') + "/?surface=" + Uri.EscapeDataString(_surface)
                 + (string.IsNullOrEmpty(_query) ? "" : "&" + _query);
            Browser.Navigate(new Uri(_url));
        }
        catch (Exception ex)
        {
            TitleText.Text = "— failed: " + ex.Message;
        }
    }

    private void Reload_Click(object? sender, RoutedEventArgs e)
    {
        if (_url != null) Browser.Navigate(new Uri(_url));
    }

    private void DevTools_Click(object? sender, RoutedEventArgs e) => Helpers.WebViewDevTools.TryOpen(Browser);

    private void TitleBar_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginMoveDrag(e);
    }

    private void Min_Click(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Max_Click(object? sender, RoutedEventArgs e)
        => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void Close_Click(object? sender, RoutedEventArgs e) => Close();
}
