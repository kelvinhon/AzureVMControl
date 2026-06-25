using AzureVMControl.Helpers;
using Microsoft.Web.WebView2.Core;

namespace AzureVMControl.Forms;

/// <summary>
/// Modal popup that embeds a WebView2 browser and navigates to Google's OAuth
/// consent page. The user types their Google username and password directly in
/// this in-app window — no system browser is opened.
///
/// After successful login Google redirects to our localhost callback URI;
/// we intercept that navigation to extract the authorization code.
/// </summary>
public partial class GoogleLoginForm : Form
{
    private readonly string _authUrl;
    private readonly string _redirectPrefix;

    /// <summary>The OAuth authorization code captured after successful login.</summary>
    public string? AuthCode { get; private set; }

    public GoogleLoginForm(string authUrl, string redirectPrefix)
    {
        _authUrl        = authUrl;
        _redirectPrefix = redirectPrefix;

        InitializeComponent();
        Win11Theme.Apply(this);
        Win11Theme.WireSecondaryHover(btnCancel);
        btnCancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        try
        {
            lblStatus.Text = "Connecting to Google…";
            await webView.EnsureCoreWebView2Async();

            // Intercept navigation so we can catch the OAuth redirect
            webView.CoreWebView2.NavigationStarting  += OnNavigationStarting;
            webView.CoreWebView2.NavigationCompleted += OnNavigationCompleted;

            // Navigate to the Google OAuth consent / sign-in page
            webView.CoreWebView2.Navigate(_authUrl);
        }
        catch (Exception ex)
        {
            lblStatus.Text      = $"WebView2 not available: {ex.Message}";
            lblStatus.ForeColor = Color.FromArgb(196, 43, 28);
        }
    }

    // ── Navigation events ─────────────────────────────────────────────────────

    private void OnNavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
    {
        // When Google redirects to our localhost callback URI, capture the code
        if (!e.Uri.StartsWith(_redirectPrefix, StringComparison.OrdinalIgnoreCase)) return;

        e.Cancel     = true;
        AuthCode     = GetQueryParam(e.Uri, "code");
        DialogResult = AuthCode is not null ? DialogResult.OK : DialogResult.Cancel;
        BeginInvoke(Close);
    }

    private void OnNavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        if (!e.IsSuccess)
            lblStatus.Text = "Page load failed — check your internet connection.";
        else
            lblStatus.Text = string.Empty;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static string? GetQueryParam(string url, string key)
    {
        var q = url.IndexOf('?');
        if (q < 0) return null;
        foreach (var part in url[(q + 1)..].Split('&'))
        {
            var eq = part.IndexOf('=');
            if (eq < 0) continue;
            if (Uri.UnescapeDataString(part[..eq]) == key)
                return Uri.UnescapeDataString(part[(eq + 1)..]);
        }
        return null;
    }
}
