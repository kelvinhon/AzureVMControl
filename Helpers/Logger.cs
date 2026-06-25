using System.Text;

namespace AzureVMControl.Helpers;

/// <summary>
/// Centralised logger that writes timestamped messages to the UI console TextBox
/// and optionally to a rolling log file.
/// </summary>
public sealed class Logger
{
    private TextBox? _consoleBox;
    private readonly string _logDirectory;
    private readonly int _retentionDays;
    private readonly object _fileLock = new();

    /// <summary>
    /// Initialises the logger.
    /// </summary>
    /// <param name="consoleBox">WinForms TextBox used as the in-app console (may be null in tests).</param>
    /// <param name="logDirectory">Directory to write rolling .log files. Defaults to %APPDATA%\AzureVMControl\Logs.</param>
    /// <param name="retentionDays">Days of log files to retain before pruning.</param>
    public Logger(TextBox? consoleBox = null, string? logDirectory = null, int retentionDays = 30)
    {
        _consoleBox = consoleBox;
        _retentionDays = retentionDays;
        _logDirectory = logDirectory
            ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "AzureVMControl",
                "Logs");

        Directory.CreateDirectory(_logDirectory);
        PruneOldLogs();
    }

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>
    /// Attaches (or replaces) the UI TextBox used as the in-app console.
    /// Call this after the WinForms form has been created.
    /// </summary>
    public void SetConsoleBox(TextBox consoleBox) => _consoleBox = consoleBox;

    public void Info(string message)    => Write("INFO ", message);
    public void Warning(string message) => Write("WARN ", message);
    public void Error(string message)   => Write("ERROR", message);

    public void Error(string message, Exception ex) =>
        Write("ERROR", $"{message}{Environment.NewLine}  {ex.GetType().Name}: {ex.Message}");

    // ── Internal ──────────────────────────────────────────────────────────────

    private void Write(string level, string message)
    {
        string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        string line = $"[{timestamp}] [{level}] {message}";

        AppendToConsole(line);
        AppendToFile(line);
    }

    private void AppendToConsole(string line)
    {
        if (_consoleBox is null) return;

        // Must be invoked on the UI thread.
        if (_consoleBox.InvokeRequired)
        {
            _consoleBox.BeginInvoke(() => AppendToConsole(line));
            return;
        }

        _consoleBox.AppendText(line + Environment.NewLine);
        _consoleBox.ScrollToCaret();
    }

    private void AppendToFile(string line)
    {
        try
        {
            string filePath = Path.Combine(
                _logDirectory,
                $"AzureVMControl_{DateTime.Now:yyyy-MM-dd}.log");

            lock (_fileLock)
            {
                File.AppendAllText(filePath, line + Environment.NewLine, Encoding.UTF8);
            }
        }
        catch
        {
            // Swallow file I/O errors so a logging failure never crashes the app.
        }
    }

    private void PruneOldLogs()
    {
        try
        {
            var cutoff = DateTime.Now.AddDays(-_retentionDays);
            foreach (var file in Directory.GetFiles(_logDirectory, "*.log"))
            {
                if (File.GetCreationTime(file) < cutoff)
                    File.Delete(file);
            }
        }
        catch
        {
            // Non-critical — silently ignore pruning failures.
        }
    }
}
