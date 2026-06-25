using System.Text.Json;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Google.Apis.Util.Store;
using AzureVMControl.Configuration;
using AzureVMControl.Helpers;
using AzureVMControl.Models;

namespace AzureVMControl.Services;

/// <summary>
/// Bidirectional profile sync with Google Drive.
/// Profiles are stored as "AzureVMControl_Profiles.json" in the user's Drive.
///
/// Authentication: clicking "Sync with Google" opens an in-app popup (WebView2)
/// showing Google's sign-in page. The user types their Google username and password
/// directly in that popup — no system browser opens and no extra setup is required
/// for the end-user.
///
/// One-time developer setup (required to enable the feature):
///   1. Go to https://console.cloud.google.com
///   2. Create a project → Enable the Google Drive API
///   3. Create OAuth 2.0 credentials → Desktop application → Download JSON
///   4. Copy Client ID and Client Secret into appsettings.json → Google section
///
/// Security: EncryptedClientSecret is NEVER uploaded — it is DPAPI-bound to the
/// local machine and cannot be decrypted by another user or machine.
/// </summary>
public sealed class GoogleSyncService
{
    private const string DriveFileName   = "AzureVMControl_Profiles.json";
    private const string ApplicationName = "AzureVMControl";

    private readonly string  _clientId;
    private readonly string  _clientSecret;
    private readonly string  _tokenStorePath;
    private readonly Logger  _logger;

    private UserCredential? _credential;

    public bool IsAuthenticated => _credential is not null;

    public GoogleSyncService(AppSettings settings, Logger logger)
    {
        _clientId       = settings.Google.ClientId;
        _clientSecret   = settings.Google.ClientSecret;
        _tokenStorePath = !string.IsNullOrWhiteSpace(settings.Google.TokenStorePath)
            ? settings.Google.TokenStorePath
            : Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "AzureVMControl", "google_token");
        _logger = logger;
    }

    /// <summary>
    /// Authenticates with Google by showing an in-app WebView2 popup.
    /// The user signs in with their Google credentials directly in the popup —
    /// no system browser opens and no end-user configuration is required.
    /// Returns false if the developer has not yet configured OAuth credentials.
    /// </summary>
    /// <param name="ownerForm">
    ///   WinForms form that owns the login popup. Must be passed from the UI thread.
    /// </param>
    public async Task<(bool Success, string Message)> AuthenticateAsync(
        Form? ownerForm = null, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_clientId) || string.IsNullOrWhiteSpace(_clientSecret))
            return (false,
                "Google sync is not yet configured.\n\n" +
                "One-time developer setup:\n" +
                "1. Go to https://console.cloud.google.com\n" +
                "2. Create a project → Enable the Google Drive API\n" +
                "3. Create OAuth 2.0 credentials (Desktop application)\n" +
                "4. Add ClientId and ClientSecret to appsettings.json → Google section");

        try
        {
            _logger.Info("Showing Google sign-in popup...");
            Directory.CreateDirectory(_tokenStorePath);

            // WebViewCodeReceiver shows an in-app browser popup instead of opening
            // the system browser — the user types their Google credentials in-app.
            var receiver = new WebViewCodeReceiver(ownerForm);

            _credential = await GoogleWebAuthorizationBroker.AuthorizeAsync(
                new ClientSecrets { ClientId = _clientId, ClientSecret = _clientSecret },
                [DriveService.Scope.DriveFile],
                "user",
                ct,
                new FileDataStore(_tokenStorePath, fullPath: true),
                receiver);

            _logger.Info("Google authentication successful.");
            return (true, "Signed in to Google successfully.");
        }
        catch (OperationCanceledException)
        {
            return (false, "Sign-in cancelled.");
        }
        catch (Exception ex)
        {
            _logger.Error("Google authentication failed", ex);
            return (false, $"Sign-in failed:\n{ex.Message}");
        }
    }

    /// <summary>
    /// Bidirectional sync. Local profiles take precedence for existing names;
    /// new remote-only profiles are added locally (without secrets).
    /// Returns the merged list and a human-readable summary.
    /// </summary>
    public async Task<(bool Success, List<TenantConfiguration> MergedProfiles, string Message)>
        SyncAsync(List<TenantConfiguration> localProfiles, CancellationToken ct = default)
    {
        if (_credential is null)
            return (false, localProfiles, "Not authenticated. Please authenticate first.");

        try
        {
            using var svc = BuildDriveService();

            var remoteFileId = await FindRemoteFileAsync(svc, ct);
            var remoteProfiles = new List<TenantConfiguration>();

            if (remoteFileId is not null)
            {
                _logger.Info("Downloading profiles from Google Drive...");
                remoteProfiles = await DownloadProfilesAsync(svc, remoteFileId, ct);
                _logger.Info($"  Found {remoteProfiles.Count} remote profile(s).");
            }
            else
            {
                _logger.Info("No remote profiles file found — creating it now.");
            }

            // Union merge: local wins for same-name conflicts; add new remote profiles
            var merged     = Merge(localProfiles, remoteProfiles);
            var addedCount = merged.Count - localProfiles.Count;

            // Upload merged list WITHOUT secrets
            var uploadList = merged.Select(StripSecret).ToList();
            await UploadProfilesAsync(svc, uploadList, remoteFileId, ct);
            _logger.Info($"Uploaded {merged.Count} profile(s) to Google Drive.");

            var msg = addedCount > 0
                ? $"Sync complete.\n\n{addedCount} new profile(s) added from Google Drive.\n\n" +
                  "Note: Client Secrets must be re-entered for newly synced profiles."
                : "Sync complete — all profiles are up to date.";

            return (true, merged, msg);
        }
        catch (Exception ex)
        {
            _logger.Error("Google Drive sync failed", ex);
            return (false, localProfiles, $"Sync failed:\n{ex.Message}");
        }
    }

    /// <summary>Revoke the stored token and sign out.</summary>
    public async Task SignOutAsync()
    {
        if (_credential is not null)
        {
            try { await _credential.RevokeTokenAsync(CancellationToken.None); }
            catch { /* Best-effort revocation */ }
            _credential = null;
        }

        if (Directory.Exists(_tokenStorePath))
            foreach (var f in Directory.GetFiles(_tokenStorePath))
                try { File.Delete(f); } catch { }

        _logger.Info("Signed out from Google.");
    }

    // ── Private helpers ────────────────────────────────────────────────────────

    private DriveService BuildDriveService() =>
        new(new BaseClientService.Initializer
        {
            HttpClientInitializer = _credential,
            ApplicationName       = ApplicationName
        });

    private static async Task<string?> FindRemoteFileAsync(DriveService svc, CancellationToken ct)
    {
        var req    = svc.Files.List();
        req.Q      = $"name = '{DriveFileName}' and trashed = false";
        req.Fields = "files(id, name)";
        req.Spaces = "drive";
        var result = await req.ExecuteAsync(ct);
        return result.Files?.FirstOrDefault()?.Id;
    }

    private static async Task<List<TenantConfiguration>> DownloadProfilesAsync(
        DriveService svc, string fileId, CancellationToken ct)
    {
        using var stream = new MemoryStream();
        await svc.Files.Get(fileId).DownloadAsync(stream, ct);
        stream.Position = 0;
        var json = System.Text.Encoding.UTF8.GetString(stream.ToArray());
        return JsonSerializer.Deserialize<List<TenantConfiguration>>(
                   json,
                   new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
               ?? [];
    }

    private static async Task UploadProfilesAsync(
        DriveService svc, List<TenantConfiguration> profiles, string? existingFileId, CancellationToken ct)
    {
        var json    = JsonSerializer.Serialize(profiles, new JsonSerializerOptions { WriteIndented = true });
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(json));

        var meta = new Google.Apis.Drive.v3.Data.File
        {
            Name     = DriveFileName,
            MimeType = "application/json"
        };

        if (existingFileId is not null)
            await svc.Files.Update(meta, existingFileId, stream, "application/json").UploadAsync(ct);
        else
            await svc.Files.Create(meta, stream, "application/json").UploadAsync(ct);
    }

    private static List<TenantConfiguration> Merge(
        List<TenantConfiguration> local, List<TenantConfiguration> remote)
    {
        var merged     = local.Select(Clone).ToList();
        var localNames = local
            .Select(p => p.ProfileName.ToLowerInvariant())
            .ToHashSet();

        foreach (var r in remote.Where(r => !localNames.Contains(r.ProfileName.ToLowerInvariant())))
            merged.Add(Clone(r));

        return merged;
    }

    private static TenantConfiguration Clone(TenantConfiguration src) => new()
    {
        ProfileName           = src.ProfileName,
        TenantId              = src.TenantId,
        SubscriptionId        = src.SubscriptionId,
        ClientId              = src.ClientId,
        EncryptedClientSecret = src.EncryptedClientSecret,
        AzureEnvironment      = src.AzureEnvironment
    };

    private static TenantConfiguration StripSecret(TenantConfiguration src) => new()
    {
        ProfileName           = src.ProfileName,
        TenantId              = src.TenantId,
        SubscriptionId        = src.SubscriptionId,
        ClientId              = src.ClientId,
        EncryptedClientSecret = string.Empty,   // Never upload DPAPI-encrypted blobs
        AzureEnvironment      = src.AzureEnvironment
    };
}
