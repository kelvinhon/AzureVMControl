using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Requests;
using Google.Apis.Auth.OAuth2.Responses;
using AzureVMControl.Forms;

namespace AzureVMControl.Services;

/// <summary>
/// Custom ICodeReceiver that shows an in-app WebView2 popup instead of opening
/// the system browser.
///
/// GoogleWebAuthorizationBroker calls ReceiveCodeAsync when it needs to show the
/// OAuth consent page. We intercept that call, display GoogleLoginForm (a modal
/// WebView2 window), capture the auth code from the redirect URI, and return it
/// to the SDK.
/// </summary>
public sealed class WebViewCodeReceiver : ICodeReceiver
{
    private readonly Form? _ownerForm;
    private readonly SynchronizationContext? _uiContext;
    private readonly int _port;

    /// <param name="ownerForm">
    ///   The WinForms form that owns the login popup.
    ///   Must be passed from the UI thread so we can capture the sync context.
    /// </param>
    public WebViewCodeReceiver(Form? ownerForm = null)
    {
        _ownerForm = ownerForm;
        _uiContext = SynchronizationContext.Current;   // capture UI sync context
        _port      = FreeTcpPort();
    }

    /// <summary>Localhost callback URI Google redirects to after login.</summary>
    public string RedirectUri => $"http://127.0.0.1:{_port}/";

    /// <summary>
    /// Called by the Google SDK when it has built the authorization URL.
    /// We override RedirectUri on the request, then show the WebView2 popup on
    /// the UI thread and wait for the user to finish logging in.
    /// </summary>
    public Task<AuthorizationCodeResponseUrl> ReceiveCodeAsync(
        AuthorizationCodeRequestUrl url, CancellationToken ct)
    {
        // Tell Google to redirect back to our local address after login
        url.RedirectUri = RedirectUri;
        var authUri = url.Build().AbsoluteUri;

        var tcs = new TaskCompletionSource<AuthorizationCodeResponseUrl>();

        void ShowLogin()
        {
            try
            {
                using var dlg    = new GoogleLoginForm(authUri, RedirectUri);
                var result       = _ownerForm is not null
                    ? dlg.ShowDialog(_ownerForm)
                    : dlg.ShowDialog();

                tcs.SetResult(new AuthorizationCodeResponseUrl
                {
                    Code  = dlg.AuthCode,
                    Error = result == DialogResult.OK ? null : "access_denied"
                });
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        }

        // Marshal to the UI thread so WinForms controls can be created safely.
        // SynchronizationContext.Post is non-blocking — it queues the delegate and
        // returns immediately, so the awaiting side gets the Task without deadlock.
        if (_uiContext is not null)
            _uiContext.Post(_ => ShowLogin(), null);
        else
            ShowLogin();

        return tcs.Task;
    }

    private static int FreeTcpPort()
    {
        var l = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        l.Start();
        var port = ((System.Net.IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return port;
    }
}
