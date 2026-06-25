using Azure.ResourceManager;
using Azure.ResourceManager.Resources;
using AzureVMControl.Helpers;
using AzureVMControl.Models;

namespace AzureVMControl.Services;

/// <summary>
/// Retrieves Azure tenants accessible to the authenticated identity.
/// </summary>
public sealed class AzureTenantService
{
    private readonly AzureAuthenticationService _authService;
    private readonly Logger _logger;

    public AzureTenantService(AzureAuthenticationService authService, Logger logger)
    {
        _authService = authService;
        _logger = logger;
    }

    /// <summary>
    /// Returns all tenants visible to the current credential.
    /// </summary>
    public async Task<IReadOnlyList<TenantModel>> GetTenantsAsync(
        CancellationToken cancellationToken = default)
    {
        _logger.Info("Loading Azure tenants...");

        // DefaultAzureCredential — no profile context required for tenant discovery
        var credential = new Azure.Identity.DefaultAzureCredential(
            new Azure.Identity.DefaultAzureCredentialOptions
            {
                ExcludeInteractiveBrowserCredential = true
            });
        var armClient = new ArmClient(credential);

        var tenants = new List<TenantModel>();

        await foreach (TenantResource tenant in
            armClient.GetTenants().GetAllAsync(cancellationToken: cancellationToken))
        {
            var model = new TenantModel
            {
                TenantId      = tenant.Data.TenantId?.ToString() ?? string.Empty,
                DisplayName   = tenant.Data.DisplayName ?? string.Empty,
                DefaultDomain = tenant.Data.DefaultDomain ?? string.Empty
            };

            tenants.Add(model);
            _logger.Info($"  Found tenant: {model.DisplayName} ({model.TenantId})");
        }

        _logger.Info($"Loaded {tenants.Count} tenant(s).");
        return tenants;
    }
}
