using Azure.Core;
using Azure.ResourceManager;
using AzureVMControl.Helpers;
using AzureVMControl.Models;

namespace AzureVMControl.Services;

/// <summary>
/// Retrieves Azure Resource Groups for the subscription in a <see cref="TenantConfiguration"/>.
/// Uses the profile's explicit SubscriptionId — no cross-tenant enumeration needed.
/// </summary>
public sealed class AzureResourceGroupService
{
    private readonly AzureAuthenticationService _authService;
    private readonly Logger _logger;

    public AzureResourceGroupService(AzureAuthenticationService authService, Logger logger)
    {
        _authService = authService;
        _logger = logger;
    }

    /// <summary>Returns all Resource Groups in the profile's subscription, sorted by name.</summary>
    public async Task<IReadOnlyList<ResourceGroupModel>> GetResourceGroupsAsync(
        TenantConfiguration profile,
        CancellationToken cancellationToken = default)
    {
        _logger.Info($"Loading resource groups for profile '{profile.ProfileName}'...");

        var credential = _authService.BuildCredential(profile);
        var armOptions = _authService.BuildArmClientOptions(profile);
        var armClient  = new ArmClient(credential, profile.SubscriptionId, armOptions);

        var subRef = armClient.GetSubscriptionResource(
            new ResourceIdentifier($"/subscriptions/{profile.SubscriptionId}"));

        var results = new List<ResourceGroupModel>();

        await foreach (var rg in subRef
            .GetResourceGroups()
            .GetAllAsync(cancellationToken: cancellationToken))
        {
            results.Add(new ResourceGroupModel
            {
                SubscriptionId    = profile.SubscriptionId,
                Name              = rg.Data.Name,
                Location          = rg.Data.Location.ToString(),
                ProvisioningState = rg.Data.ResourceGroupProvisioningState ?? string.Empty
            });
        }

        results.Sort((a, b) =>
            string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));

        _logger.Info($"Loaded {results.Count} resource group(s).");
        return results;
    }
}
