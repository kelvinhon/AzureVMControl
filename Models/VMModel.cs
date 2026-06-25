namespace AzureVMControl.Models;

/// <summary>
/// Represents an Azure Virtual Machine.
/// </summary>
public class VMModel
{
    /// <summary>Azure subscription ID.</summary>
    public string SubscriptionId { get; set; } = string.Empty;

    /// <summary>Resource Group name that contains this VM.</summary>
    public string ResourceGroupName { get; set; } = string.Empty;

    /// <summary>VM resource name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Azure region.</summary>
    public string Location { get; set; } = string.Empty;

    /// <summary>VM size SKU (e.g. Standard_D2s_v3).</summary>
    public string Size { get; set; } = string.Empty;

    /// <summary>Current power state as returned by the Azure API.</summary>
    public string PowerState { get; set; } = VMPowerState.Unknown;

    /// <summary>OS type: Windows or Linux.</summary>
    public string OsType { get; set; } = string.Empty;

    /// <inheritdoc />
    public override string ToString() => Name;
}

/// <summary>
/// Well-known Azure VM power state constants.
/// </summary>
public static class VMPowerState
{
    public const string Running = "Running";
    public const string Stopped = "Stopped";
    public const string Deallocated = "Deallocated";
    public const string Deallocating = "Deallocating";
    public const string Starting = "Starting";
    public const string Stopping = "Stopping";
    public const string Unknown = "Unknown";

    /// <summary>
    /// Converts a raw Azure power-state string (e.g. "PowerState/running") to a
    /// display-friendly string used in the UI.
    /// </summary>
    public static string FromAzureState(string? azureState)
    {
        if (string.IsNullOrWhiteSpace(azureState))
            return Unknown;

        return azureState.ToLowerInvariant() switch
        {
            "powerstate/running"      => Running,
            "powerstate/stopped"      => Stopped,
            "powerstate/deallocated"  => Deallocated,
            "powerstate/deallocating" => Deallocating,
            "powerstate/starting"     => Starting,
            "powerstate/stopping"     => Stopping,
            _                         => azureState  // pass through unrecognised values
        };
    }
}
