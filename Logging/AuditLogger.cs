using System.Text;
using AzureVMControl.Models;

namespace AzureVMControl.Logging;

/// <summary>
/// Writes a structured, append-only audit trail of all VM operations.
/// One CSV file per day in %APPDATA%\AzureVMControl\Audit\.
/// </summary>
public sealed class AuditLogger
{
    private readonly string _logDirectory;
    private readonly object _lock = new();

    private const string Header =
        "Timestamp,User,Profile,TenantId,SubscriptionId,ResourceGroup,VM,Action,Result";

    public AuditLogger(string? logDirectory = null)
    {
        _logDirectory = logDirectory
            ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "AzureVMControl", "Audit");
        Directory.CreateDirectory(_logDirectory);
    }

    /// <summary>
    /// Records a VM operation to the daily audit log.
    /// </summary>
    /// <param name="profile">Active tenant profile at time of operation.</param>
    /// <param name="resourceGroup">Azure resource group name.</param>
    /// <param name="vmName">Virtual machine name.</param>
    /// <param name="action">Operation performed (e.g. "Start", "Shutdown").</param>
    /// <param name="result">Outcome — "Success", "Cancelled", or the error message.</param>
    public void Log(
        TenantConfiguration profile,
        string resourceGroup,
        string vmName,
        string action,
        string result)
    {
        var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        var osUser = $"{Environment.MachineName}\\{Environment.UserName}";

        var line = string.Join(",",
            Csv(timestamp),
            Csv(osUser),
            Csv(profile.ProfileName),
            Csv(profile.TenantId),
            Csv(profile.SubscriptionId),
            Csv(resourceGroup),
            Csv(vmName),
            Csv(action),
            Csv(result));

        try
        {
            var filePath = Path.Combine(_logDirectory, $"Audit_{DateTime.Now:yyyy-MM-dd}.csv");
            lock (_lock)
            {
                bool newFile = !File.Exists(filePath);
                var sb = new StringBuilder();
                if (newFile) sb.AppendLine(Header);
                sb.AppendLine(line);
                File.AppendAllText(filePath, sb.ToString(), Encoding.UTF8);
            }
        }
        catch
        {
            // Audit failure must never crash the application.
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static string Csv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }
}
