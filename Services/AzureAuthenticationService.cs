using Azure.Core;
using Azure.Identity;
using Azure.ResourceManager;
using AzureVMControl.Helpers;
using AzureVMControl.Models;
using AzureVMControl.Security;

namespace AzureVMControl.Services;

/// <summary>
/// Builds Azure credentials and ARM client options from a <see cref="TenantConfiguration"/>
/// profile. Credentials are not cached — each service call builds a fresh credential so
/// that profile switches take effect immediately without stale-token issues.
/// </summary>
public sealed class AzureAuthenticationService
{
    private readonly Logger _logger;

    public AzureAuthenticationService(Logger logger) => _logger = logger;

    // ── Credential factory ────────────────────────────────────────────────────

    /// <summary>
    /// Returns a <see cref="TokenCredential"/> suited to the profile's auth mode:
    /// Service Principal when ClientId + Secret are present, DefaultAzureCredential otherwise.
    /// </summary>
    public TokenCredential BuildCredential(TenantConfiguration profile)
    {
        if (profile.UseServicePrincipal)
        {
            _logger.Info($"[Auth] Service Principal — profile '{profile.ProfileName}' / client {profile.ClientId}");
            string secret;
            try
            {
                secret = EncryptionHelper.Unprotect(profile.EncryptedClientSecret);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"Failed to decrypt client secret for profile '{profile.ProfileName}'. " +
                    "The secret may have been encrypted by a different Windows user.", ex);
            }

            var (authorityHost, _) = ResolveEnvironment(profile.AzureEnvironment);
            return new ClientSecretCredential(
                profile.TenantId,
                profile.ClientId,
                secret,
                new ClientSecretCredentialOptions { AuthorityHost = authorityHost });
        }
        else
        {
            _logger.Info($"[Auth] DefaultAzureCredential — profile '{profile.ProfileName}'");
            return new DefaultAzureCredential(new DefaultAzureCredentialOptions
            {
                TenantId = string.IsNullOrWhiteSpace(profile.TenantId) ? null : profile.TenantId,
                ExcludeInteractiveBrowserCredential = true
            });
        }
    }

    /// <summary>Returns ARM client options configured for the profile's Azure cloud environment.</summary>
    public ArmClientOptions BuildArmClientOptions(TenantConfiguration profile)
    {
        var (_, armEnv) = ResolveEnvironment(profile.AzureEnvironment);
        return new ArmClientOptions { Environment = armEnv };
    }

    // ── Connection test ───────────────────────────────────────────────────────

    /// <summary>
    /// Verifies that the profile credentials can reach the configured subscription.
    /// Returns (true, success message) or (false, error message) — never throws.
    /// </summary>
    public async Task<(bool Success, string Message)> TestConnectionAsync(
        TenantConfiguration profile,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.Info($"[Auth] Testing connection for profile '{profile.ProfileName}'...");

            var credential = BuildCredential(profile);
            var armOptions = BuildArmClientOptions(profile);
            var armClient = new ArmClient(credential, profile.SubscriptionId, armOptions);

            var subId = new Azure.Core.ResourceIdentifier(
                $"/subscriptions/{profile.SubscriptionId}");
            var subResource = armClient.GetSubscriptionResource(subId);
            var response = await subResource.GetAsync(cancellationToken);

            var msg = $"✓ Authentication successful\nSubscription: {response.Value.Data.DisplayName}";
            _logger.Info($"[Auth] {msg}");
            return (true, msg);
        }
        catch (Exception ex)
        {
            var msg = $"✗ Authentication failed:\n{ex.Message}";
            _logger.Warning($"[Auth] {msg}");
            return (false, msg);
        }
    }

    // ── Environment resolution ────────────────────────────────────────────────

    /// <summary>
    /// Maps a user-facing environment string to the matching Azure authority host and
    /// ARM environment. BOTH must be set to the same cloud — mismatched values cause 401s.
    /// </summary>
    public static (Uri AuthorityHost, ArmEnvironment ArmEnv) ResolveEnvironment(string env) =>
        env switch
        {
            "Government" => (AzureAuthorityHosts.AzureGovernment, ArmEnvironment.AzureGovernment),
            "China"      => (AzureAuthorityHosts.AzureChina,      ArmEnvironment.AzureChina),
            _            => (AzureAuthorityHosts.AzurePublicCloud, ArmEnvironment.AzurePublicCloud)
        };
}
