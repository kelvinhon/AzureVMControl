using Azure;
using Azure.Core;
using Azure.ResourceManager;
using Azure.ResourceManager.Compute;
using Azure.ResourceManager.Resources;
using AzureVMControl.Helpers;
using AzureVMControl.Logging;
using AzureVMControl.Models;

namespace AzureVMControl.Services;

/// <summary>
/// VM enumeration and power-management. Every mutating operation emits an audit-log entry
/// regardless of success or failure.
/// </summary>
public sealed class AzureVMService
{
    private readonly AzureAuthenticationService _authService;
    private readonly AuditLogger _auditLogger;
    private readonly Logger _logger;

    public AzureVMService(
        AzureAuthenticationService authService,
        AuditLogger auditLogger,
        Logger logger)
    {
        _authService  = authService;
        _auditLogger  = auditLogger;
        _logger       = logger;
    }

    // ── Enumeration ───────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<VMModel>> GetVirtualMachinesAsync(
        TenantConfiguration profile,
        string resourceGroupName,
        CancellationToken cancellationToken = default)
    {
        _logger.Info($"Loading VMs in '{resourceGroupName}'...");

        var armClient = BuildClient(profile);
        var rg        = await GetRgAsync(armClient, profile.SubscriptionId, resourceGroupName, cancellationToken);
        var vms       = new List<VMModel>();

        await foreach (var vm in rg.GetVirtualMachines()
            .GetAllAsync(cancellationToken: cancellationToken))
        {
            vms.Add(new VMModel
            {
                SubscriptionId    = profile.SubscriptionId,
                ResourceGroupName = resourceGroupName,
                Name              = vm.Data.Name,
                Location          = vm.Data.Location.ToString(),
                Size              = vm.Data.HardwareProfile?.VmSize?.ToString() ?? string.Empty,
                OsType            = vm.Data.StorageProfile?.OSDisk?.OSType?.ToString() ?? string.Empty,
                PowerState        = VMPowerState.Unknown
            });
        }

        vms.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        _logger.Info($"Loaded {vms.Count} VM(s).");
        return vms;
    }

    // ── Status ────────────────────────────────────────────────────────────────

    public async Task<string> GetVMStatusAsync(
        TenantConfiguration profile,
        VMModel vm,
        CancellationToken cancellationToken = default)
    {
        _logger.Info($"Retrieving status for '{vm.Name}'...");

        var vmResource = await GetVmResourceAsync(BuildClient(profile), vm, cancellationToken);
        var view       = await vmResource.InstanceViewAsync(cancellationToken: cancellationToken);

        foreach (var status in view.Value.Statuses)
        {
            if (status.Code?.StartsWith("PowerState/", StringComparison.OrdinalIgnoreCase) == true)
            {
                var state = VMPowerState.FromAzureState(status.Code);
                _logger.Info($"'{vm.Name}' → {state}");
                return state;
            }
        }

        _logger.Warning($"Could not read power state for '{vm.Name}'.");
        return VMPowerState.Unknown;
    }

    // ── Power operations ──────────────────────────────────────────────────────

    public async Task StartVMAsync(
        TenantConfiguration profile,
        VMModel vm,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        _logger.Info($"=== Start VM: {vm.Name} ===");
        progress?.Report($"Sending Start command to '{vm.Name}'...");

        try
        {
            var vmResource = await GetVmResourceAsync(BuildClient(profile), vm, cancellationToken);
            await vmResource.PowerOnAsync(WaitUntil.Completed, cancellationToken: cancellationToken);

            _logger.Info($"'{vm.Name}' started successfully.");
            progress?.Report($"VM '{vm.Name}' started successfully.");
            _auditLogger.Log(profile, vm.ResourceGroupName, vm.Name, "Start", "Success");
        }
        catch (OperationCanceledException)
        {
            _auditLogger.Log(profile, vm.ResourceGroupName, vm.Name, "Start", "Cancelled");
            throw;
        }
        catch (Exception ex)
        {
            _auditLogger.Log(profile, vm.ResourceGroupName, vm.Name, "Start", $"Failed: {ex.Message}");
            throw;
        }
    }

    public async Task ShutdownVMAsync(
        TenantConfiguration profile,
        VMModel vm,
        bool skipShutdown = false,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        _logger.Info($"=== Shutdown VM: {vm.Name} (skipShutdown={skipShutdown}) ===");
        progress?.Report($"Sending Shutdown command to '{vm.Name}'...");

        try
        {
            var vmResource = await GetVmResourceAsync(BuildClient(profile), vm, cancellationToken);
            await vmResource.PowerOffAsync(
                WaitUntil.Completed,
                skipShutdown: skipShutdown,
                cancellationToken: cancellationToken);

            _logger.Info($"'{vm.Name}' shut down successfully.");
            progress?.Report($"VM '{vm.Name}' shut down successfully.");
            _auditLogger.Log(profile, vm.ResourceGroupName, vm.Name, "Shutdown", "Success");
        }
        catch (OperationCanceledException)
        {
            _auditLogger.Log(profile, vm.ResourceGroupName, vm.Name, "Shutdown", "Cancelled");
            throw;
        }
        catch (Exception ex)
        {
            _auditLogger.Log(profile, vm.ResourceGroupName, vm.Name, "Shutdown", $"Failed: {ex.Message}");
            throw;
        }
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private ArmClient BuildClient(TenantConfiguration profile) =>
        new ArmClient(
            _authService.BuildCredential(profile),
            profile.SubscriptionId,
            _authService.BuildArmClientOptions(profile));

    private static async Task<ResourceGroupResource> GetRgAsync(
        ArmClient client,
        string subscriptionId,
        string rgName,
        CancellationToken ct)
    {
        var sub      = client.GetSubscriptionResource(new ResourceIdentifier($"/subscriptions/{subscriptionId}"));
        var response = await sub.GetResourceGroupAsync(rgName, ct);
        return response.Value;
    }

    private static async Task<VirtualMachineResource> GetVmResourceAsync(
        ArmClient client,
        VMModel vm,
        CancellationToken ct)
    {
        var rg       = await GetRgAsync(client, vm.SubscriptionId, vm.ResourceGroupName, ct);
        var response = await rg.GetVirtualMachineAsync(vm.Name, cancellationToken: ct);
        return response.Value;
    }
}
