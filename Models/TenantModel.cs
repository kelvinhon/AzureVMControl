namespace AzureVMControl.Models;

/// <summary>
/// Represents an Azure tenant available to the authenticated user.
/// </summary>
public class TenantModel
{
    /// <summary>Azure AD Tenant GUID.</summary>
    public string TenantId { get; set; } = string.Empty;

    /// <summary>Human-readable display name shown in the UI.</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Primary domain (e.g. contoso.onmicrosoft.com).</summary>
    public string DefaultDomain { get; set; } = string.Empty;

    /// <inheritdoc />
    public override string ToString() =>
        string.IsNullOrWhiteSpace(DisplayName) ? TenantId : DisplayName;
}
