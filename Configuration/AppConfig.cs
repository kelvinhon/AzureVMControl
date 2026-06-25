using AzureVMControl.Models;

namespace AzureVMControl.Configuration;

/// <summary>
/// Root model for config.json — stores tenant profiles and the last-used profile name.
/// Saved to %APPDATA%\AzureVMControl\config.json.
/// </summary>
public sealed class AppConfig
{
    /// <summary>All saved tenant profiles.</summary>
    public List<TenantConfiguration> Profiles { get; set; } = new();

    /// <summary>Name of the profile that was active when the app was last closed.</summary>
    public string? ActiveProfileName { get; set; }
}
