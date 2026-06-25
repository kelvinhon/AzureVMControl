using System.Text.Json;
using AzureVMControl.Configuration;
using AzureVMControl.Models;

namespace AzureVMControl.Services;

/// <summary>
/// Loads and saves tenant profiles to/from %APPDATA%\AzureVMControl\config.json.
/// Secrets within each profile remain DPAPI-encrypted blobs — this service treats
/// them as opaque strings and never decrypts them.
/// </summary>
public sealed class ConfigurationService
{
    private readonly string _configPath;
    private AppConfig _config = new();

    private static readonly JsonSerializerOptions s_jsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public ConfigurationService()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AzureVMControl");
        Directory.CreateDirectory(dir);
        _configPath = Path.Combine(dir, "config.json");
    }

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>Loads config from disk. Returns an empty config when the file doesn't exist.</summary>
    public AppConfig LoadConfig()
    {
        if (!File.Exists(_configPath))
        {
            _config = new AppConfig();
            return _config;
        }

        try
        {
            var json = File.ReadAllText(_configPath);
            _config = JsonSerializer.Deserialize<AppConfig>(json, s_jsonOptions) ?? new AppConfig();
        }
        catch
        {
            // Corrupt config — start fresh rather than crashing.
            _config = new AppConfig();
        }

        return _config;
    }

    /// <summary>Persists the given config to disk and updates the in-memory cache.</summary>
    public void SaveConfig(AppConfig config)
    {
        _config = config;
        var json = JsonSerializer.Serialize(config, s_jsonOptions);
        File.WriteAllText(_configPath, json);
    }

    /// <summary>Returns the profile that was last used, or the first profile if none recorded.</summary>
    public TenantConfiguration? GetActiveProfile()
    {
        if (_config.Profiles.Count == 0) return null;

        if (_config.ActiveProfileName is not null)
        {
            var match = _config.Profiles
                .FirstOrDefault(p => p.ProfileName == _config.ActiveProfileName);
            if (match is not null) return match;
        }

        return _config.Profiles[0];
    }

    /// <summary>Records which profile the user last selected and persists immediately.</summary>
    public void SetActiveProfile(string profileName)
    {
        _config.ActiveProfileName = profileName;
        SaveConfig(_config);
    }

    /// <summary>In-memory view of the loaded config (may differ from disk if not yet saved).</summary>
    public AppConfig Current => _config;

    /// <summary>Full path to the config file on disk.</summary>
    public string ConfigFilePath => _configPath;
}
