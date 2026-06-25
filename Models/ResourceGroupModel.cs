namespace AzureVMControl.Models;

/// <summary>
/// Represents an Azure Resource Group within a subscription/tenant.
/// </summary>
public class ResourceGroupModel
{
    /// <summary>Azure subscription ID that owns this resource group.</summary>
    public string SubscriptionId { get; set; } = string.Empty;

    /// <summary>Resource Group name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Azure region (e.g. australiaeast).</summary>
    public string Location { get; set; } = string.Empty;

    /// <summary>Provisioning state reported by ARM.</summary>
    public string ProvisioningState { get; set; } = string.Empty;

    /// <inheritdoc />
    public override string ToString() => Name;
}
