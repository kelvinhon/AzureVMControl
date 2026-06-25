using System.Text.Json.Serialization;

namespace AzureVMControl.Models;

/// <summary>
/// A saved tenant profile that fully describes how to connect to one Azure subscription.
/// Stored in %APPDATA%\AzureVMControl\config.json.
/// </summary>
public sealed class TenantConfiguration
{
    /// <summary>User-friendly display name shown in the Profile dropdown.</summary>
    public string ProfileName { get; set; } = string.Empty;

    /// <summary>Azure AD Tenant GUID (e.g. "xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx").</summary>
    public string TenantId { get; set; } = string.Empty;

    /// <summary>Target Azure Subscription GUID.</summary>
    public string SubscriptionId { get; set; } = string.Empty;

    /// <summary>App Registration / Service Principal Client ID.</summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>
    /// DPAPI-encrypted, Base64-encoded client secret.
    /// Use <see cref="Security.EncryptionHelper"/> to protect/unprotect.
    /// </summary>
    public string EncryptedClientSecret { get; set; } = string.Empty;

    /// <summary>Target cloud environment: "Global" | "Government" | "China".</summary>
    public string AzureEnvironment { get; set; } = "Global";

    // ── Computed (not persisted) ──────────────────────────────────────────────

    /// <summary>
    /// True when both ClientId and EncryptedClientSecret are present, meaning
    /// Service Principal auth will be used instead of DefaultAzureCredential.
    /// </summary>
    [JsonIgnore]
    public bool UseServicePrincipal =>
        !string.IsNullOrWhiteSpace(ClientId) &&
        !string.IsNullOrWhiteSpace(EncryptedClientSecret);

    /// <summary>Human-readable auth type label for the UI.</summary>
    [JsonIgnore]
    public string AuthLabel =>
        UseServicePrincipal ? "Enterprise Application" : "Default Azure Credential";

    /// <inheritdoc />
    public override string ToString() => ProfileName;
}
