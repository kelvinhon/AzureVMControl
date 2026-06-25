namespace AzureVMControl.Configuration;

/// <summary>Root application settings loaded from appsettings.json.</summary>
public class AppSettings
{
    public AzureSettings  Azure  { get; set; } = new();
    public UISettings     UI     { get; set; } = new();
    public GoogleSettings Google { get; set; } = new();
}

/// <summary>Azure authentication configuration (kept for legacy appsettings compatibility).</summary>
public class AzureSettings
{
    public string AuthenticationMode { get; set; } = "DefaultAzureCredential";
    public ServicePrincipalSettings ServicePrincipal { get; set; } = new();
}

public class ServicePrincipalSettings
{
    public string TenantId     { get; set; } = string.Empty;
    public string ClientId     { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
}

/// <summary>UI behaviour configuration.</summary>
public class UISettings
{
    public bool   AutoRefreshStatus { get; set; } = true;
    public int    LogRetentionDays  { get; set; } = 30;
    public string Theme             { get; set; } = "Default";
}

/// <summary>
/// Google OAuth2 credentials for the Google Drive profile sync feature.
///
/// Setup:
///   1. Go to https://console.cloud.google.com
///   2. Create a project, enable the Google Drive API
///   3. Create OAuth 2.0 credentials → Desktop application
///   4. Copy the Client ID and Client Secret here
/// </summary>
public class GoogleSettings
{
    /// <summary>OAuth2 Desktop application Client ID.</summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>OAuth2 Desktop application Client Secret.</summary>
    public string ClientSecret { get; set; } = string.Empty;

    /// <summary>
    /// Directory where the Google OAuth token is persisted between sessions.
    /// Defaults to %APPDATA%\AzureVMControl\google_token when empty.
    /// </summary>
    public string TokenStorePath { get; set; } = string.Empty;
}
