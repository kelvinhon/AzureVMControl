using AzureVMControl.Helpers;
using AzureVMControl.Logging;
using AzureVMControl.Models;
using AzureVMControl.Services;

namespace AzureVMControl.Forms;

/// <summary>
/// Main application window. All Azure operations run async so the UI thread never blocks.
/// Controls are gated behind a successful connection — only enabled after the profile
/// authenticates successfully on startup or profile change.
/// </summary>
public partial class MainForm : Form
{
    // ── Services ──────────────────────────────────────────────────────────────
    private readonly ConfigurationService _configService;
    private readonly AzureAuthenticationService _authService;
    private readonly AzureResourceGroupService _rgService;
    private readonly AzureVMService _vmService;
    private readonly AuditLogger _auditLogger;
    private readonly Logger _logger;
    private readonly GoogleSyncService _googleSync;

    // ── State ─────────────────────────────────────────────────────────────────
    private TenantConfiguration? _activeProfile;
    private CancellationTokenSource? _cts;
    private bool _isOperationRunning;

    // Connection states
    private enum ConnectionState { Disconnected, Connecting, Connected, NoProfiles }

    public MainForm(
        ConfigurationService configService,
        AzureAuthenticationService authService,
        AzureResourceGroupService rgService,
        AzureVMService vmService,
        AuditLogger auditLogger,
        Logger logger,
        GoogleSyncService googleSync)
    {
        _configService = configService;
        _authService   = authService;
        _rgService     = rgService;
        _vmService     = vmService;
        _auditLogger   = auditLogger;
        _logger        = logger;
        _googleSync    = googleSync;

        InitializeComponent();
        Win11Theme.Apply(this);
        WireEvents();
        UpdateRunButtonLabel();
    }

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        this.Icon = Win11Theme.CreateAppIcon();
        _logger.Info("AzureVMControl started.");
        await StartupAsync();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_activeProfile is not null)
            _configService.SetActiveProfile(_activeProfile.ProfileName);
        _cts?.Cancel();
        base.OnFormClosing(e);
    }

    // ── Event wiring ──────────────────────────────────────────────────────────

    private void WireEvents()
    {
        cboProfile.SelectedIndexChanged       += OnProfileChanged;
        cboResourceGroup.SelectedIndexChanged += OnResourceGroupChanged;
        cboVM.SelectedIndexChanged            += OnVmChanged;

        btnRun.Click      += OnRunClicked;
        btnRefresh.Click  += OnRefreshClicked;
        btnClearLog.Click += (_, _) => txtConsole.Clear();
        btnSettings.Click += OnSettingsClicked;

        rbStart.CheckedChanged    += (_, _) => UpdateRunButtonLabel();
        rbShutdown.CheckedChanged += (_, _) => UpdateRunButtonLabel();

        // Restore correct accent color on hover-leave (color depends on radio selection)
        btnRun.MouseLeave += (_, _) =>
            btnRun.BackColor = rbStart.Checked ? Win11Theme.Accent : Win11Theme.Danger;
    }

    // ── Startup flow ──────────────────────────────────────────────────────────

    private async Task StartupAsync()
    {
        var config = _configService.LoadConfig();

        if (config.Profiles.Count == 0)
        {
            _logger.Info("No tenant profiles configured. Open Settings to add one.");
            SetConnectionState(ConnectionState.NoProfiles);
            return;
        }

        PopulateProfileDropdown();

        // Select the last-used profile (triggers OnProfileChanged → ConnectProfileAsync)
        var active = _configService.GetActiveProfile();
        if (active is not null)
        {
            var idx = _configService.Current.Profiles.IndexOf(active);
            if (idx >= 0)
            {
                cboProfile.SelectedIndex = idx;
                return; // OnProfileChanged handles the rest
            }
        }

        // Fallback: manually connect first profile
        if (cboProfile.Items.Count > 0)
        {
            cboProfile.SelectedIndex = 0;
        }

        await Task.CompletedTask;
    }

    private void PopulateProfileDropdown()
    {
        cboProfile.Items.Clear();
        foreach (var p in _configService.Current.Profiles)
            cboProfile.Items.Add(p);
    }

    // ── Profile selection & connection ────────────────────────────────────────

    private async void OnProfileChanged(object? sender, EventArgs _)
    {
        if (cboProfile.SelectedItem is not TenantConfiguration profile) return;
        _activeProfile = profile;
        ClearResourceDropdowns();
        await ConnectProfileAsync(profile);
    }

    private async Task ConnectProfileAsync(TenantConfiguration profile)
    {
        SetConnectionState(ConnectionState.Connecting);
        _logger.Info($"Connecting to profile '{profile.ProfileName}'...");

        var (success, message) = await _authService.TestConnectionAsync(
            profile, GetCancellationToken());

        if (success)
        {
            SetConnectionState(ConnectionState.Connected);
            UpdateConnectionInfo(profile);
            _logger.Info($"Connected to profile '{profile.ProfileName}'.");
            await LoadResourceGroupsAsync(profile);
        }
        else
        {
            SetConnectionState(ConnectionState.Disconnected);
            _logger.Error($"Connection failed for profile '{profile.ProfileName}': {message}");
        }
    }

    // ── Azure operations ──────────────────────────────────────────────────────

    private async Task LoadResourceGroupsAsync(TenantConfiguration profile)
    {
        try
        {
            SetStatus("Loading resource groups...");
            var groups = await _rgService.GetResourceGroupsAsync(profile, GetCancellationToken());

            cboResourceGroup.Items.Clear();
            foreach (var rg in groups) cboResourceGroup.Items.Add(rg);

            cboResourceGroup.Enabled = cboResourceGroup.Items.Count > 0;
            if (cboResourceGroup.Items.Count > 0) cboResourceGroup.SelectedIndex = 0;
            else _logger.Warning("No resource groups found in this subscription.");

            SetStatus($"Ready — {groups.Count} resource group(s) loaded.");
        }
        catch (Exception ex)
        {
            HandleError("Failed to load resource groups", ex);
        }
    }

    private async Task LoadVMsAsync(ResourceGroupModel rg)
    {
        if (_activeProfile is null) return;
        try
        {
            SetStatus("Loading virtual machines...");
            var vms = await _vmService.GetVirtualMachinesAsync(
                _activeProfile, rg.Name, GetCancellationToken());

            cboVM.Items.Clear();
            foreach (var vm in vms) cboVM.Items.Add(vm);

            cboVM.Enabled = cboVM.Items.Count > 0;
            if (cboVM.Items.Count > 0) cboVM.SelectedIndex = 0;
            else _logger.Warning("No VMs found in this resource group.");

            SetStatus($"Ready — {vms.Count} VM(s) loaded.");
        }
        catch (Exception ex)
        {
            HandleError("Failed to load virtual machines", ex);
        }
    }

    private async Task RefreshVmStatusAsync(VMModel vm)
    {
        if (_activeProfile is null) return;
        try
        {
            SetStatus($"Retrieving status for '{vm.Name}'...");
            var state = await _vmService.GetVMStatusAsync(
                _activeProfile, vm, GetCancellationToken());
            vm.PowerState = state;
            UpdateVmStatusDisplay(state);
            SetStatus($"'{vm.Name}' → {state}");
        }
        catch (Exception ex)
        {
            HandleError($"Failed to get status for '{vm.Name}'", ex);
            UpdateVmStatusDisplay(VMPowerState.Unknown);
        }
    }

    private async Task StartVmAsync(VMModel vm)
    {
        if (_activeProfile is null) return;
        _logger.Info($"=== USER ACTION: Start VM '{vm.Name}' ===");
        var progress = MakeProgress();
        await _vmService.StartVMAsync(_activeProfile, vm, progress, GetCancellationToken());
        _auditLogger.Log(_activeProfile, vm.ResourceGroupName, vm.Name, "Start", "Success");
        await RefreshVmStatusAsync(vm);
    }

    private async Task ShutdownVmAsync(VMModel vm)
    {
        if (_activeProfile is null) return;

        var answer = MessageBox.Show(
            $"Are you sure you want to shut down \"{vm.Name}\"?",
            "Confirm Shutdown",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2);

        if (answer != DialogResult.Yes)
        {
            _logger.Info($"Shutdown cancelled by user for '{vm.Name}'.");
            _auditLogger.Log(_activeProfile, vm.ResourceGroupName, vm.Name, "Shutdown", "Cancelled");
            return;
        }

        _logger.Info($"=== USER ACTION: Shutdown VM '{vm.Name}' ===");
        var progress = MakeProgress();
        await _vmService.ShutdownVMAsync(_activeProfile, vm, skipShutdown: false, progress, GetCancellationToken());
        _auditLogger.Log(_activeProfile, vm.ResourceGroupName, vm.Name, "Shutdown", "Success");
        await RefreshVmStatusAsync(vm);
    }

    // ── Combo-box event handlers ──────────────────────────────────────────────

    private async void OnResourceGroupChanged(object? sender, EventArgs e)
    {
        if (cboResourceGroup.SelectedItem is not ResourceGroupModel rg) return;
        _logger.Info($"Resource Group selected: {rg.Name}");
        cboVM.Items.Clear();
        cboVM.Enabled = false;
        UpdateVmStatusDisplay(VMPowerState.Unknown);
        await LoadVMsAsync(rg);
    }

    private async void OnVmChanged(object? sender, EventArgs e)
    {
        if (cboVM.SelectedItem is not VMModel vm) return;
        _logger.Info($"VM selected: {vm.Name}");
        await RefreshVmStatusAsync(vm);
    }

    // ── Button handlers ───────────────────────────────────────────────────────

    private async void OnRunClicked(object? sender, EventArgs e)
    {
        if (cboVM.SelectedItem is not VMModel vm)
        {
            MessageBox.Show("Please select a Virtual Machine first.",
                "No VM Selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (rbStart.Checked)
            await ExecuteWithLockAsync(() => StartVmAsync(vm));
        else
            await ExecuteWithLockAsync(() => ShutdownVmAsync(vm));
    }

    private async void OnRefreshClicked(object? sender, EventArgs e)
    {
        _logger.Info("Manual refresh...");
        await ExecuteWithLockAsync(async () =>
        {
            ClearResourceDropdowns();
            PopulateProfileDropdown();

            if (_activeProfile is not null)
                await ConnectProfileAsync(_activeProfile);
        });
    }

    private void OnSettingsClicked(object? sender, EventArgs e)
    {
        using var form = new ConfigurationForm(_configService, _authService, _googleSync);
        var result = form.ShowDialog(this);

        if (result == DialogResult.OK)
        {
            _logger.Info("Profile configuration updated — refreshing...");
            // Reload profiles and reconnect
            _ = StartupAsync();
        }
    }

    // ── UI helpers ────────────────────────────────────────────────────────────

    private async Task ExecuteWithLockAsync(Func<Task> operation)
    {
        if (_isOperationRunning) return;

        _cts = new CancellationTokenSource();
        _isOperationRunning = true;
        SetAllControlsEnabled(false);
        ShowProgress(true);

        try
        {
            await operation();
        }
        catch (OperationCanceledException)
        {
            _logger.Info("Operation cancelled.");
            SetStatus("Cancelled.");
        }
        catch (Exception ex)
        {
            HandleError("Operation failed", ex);
        }
        finally
        {
            _isOperationRunning = false;
            _cts?.Dispose();
            _cts = null;
            SetAllControlsEnabled(true);
            ShowProgress(false);
        }
    }

    private void SetAllControlsEnabled(bool enabled)
    {
        btnRun.Enabled           = enabled && _activeProfile is not null;
        btnRefresh.Enabled       = enabled;
        btnSettings.Enabled      = enabled;
        cboProfile.Enabled       = enabled;
        cboResourceGroup.Enabled = enabled && cboResourceGroup.Items.Count > 0;
        cboVM.Enabled            = enabled && cboVM.Items.Count > 0;
        rbStart.Enabled          = enabled;
        rbShutdown.Enabled       = enabled;
    }

    private void SetConnectionState(ConnectionState state)
    {
        if (InvokeRequired) { BeginInvoke(() => SetConnectionState(state)); return; }

        switch (state)
        {
            case ConnectionState.Connected:
                pnlConnDot.BackColor = Color.FromArgb(0, 180, 80);
                lblConnStatus.Text      = "Connected";
                lblConnStatus.ForeColor = Color.FromArgb(0, 140, 60);
                btnRun.Enabled          = true;
                cboResourceGroup.Enabled = true;
                break;

            case ConnectionState.Connecting:
                pnlConnDot.BackColor = Color.FromArgb(0, 140, 210);
                lblConnStatus.Text      = "Connecting...";
                lblConnStatus.ForeColor = Color.FromArgb(0, 100, 170);
                btnRun.Enabled          = false;
                break;

            case ConnectionState.Disconnected:
                pnlConnDot.BackColor = Color.FromArgb(200, 50, 50);
                lblConnStatus.Text      = "Connection Failed";
                lblConnStatus.ForeColor = Color.FromArgb(180, 30, 30);
                btnRun.Enabled          = false;
                cboResourceGroup.Enabled = false;
                cboVM.Enabled            = false;
                break;

            case ConnectionState.NoProfiles:
                pnlConnDot.BackColor = Color.Gray;
                lblConnStatus.Text      = "No Profiles — Open Settings";
                lblConnStatus.ForeColor = Color.Gray;
                lblConnInfo.Text        = "Click ⚙ Settings to configure a tenant profile.";
                btnRun.Enabled          = false;
                cboResourceGroup.Enabled = false;
                cboVM.Enabled            = false;
                break;
        }
        pnlConnDot.Invalidate();
    }

    private void UpdateConnectionInfo(TenantConfiguration profile)
    {
        if (InvokeRequired) { BeginInvoke(() => UpdateConnectionInfo(profile)); return; }
        lblConnInfo.Text =
            $"Tenant: {profile.TenantId}   |   " +
            $"Subscription: {profile.SubscriptionId}   |   " +
            $"Auth: {profile.AuthLabel}";
    }

    private void UpdateVmStatusDisplay(string state)
    {
        if (InvokeRequired) { BeginInvoke(() => UpdateVmStatusDisplay(state)); return; }

        txtVmStatus.Text = state;

        (pnlStatusDot.BackColor, txtVmStatus.ForeColor) = state switch
        {
            VMPowerState.Running      => (Color.FromArgb(0, 180, 80),   Color.FromArgb(0, 140,  60)),
            VMPowerState.Starting     => (Color.FromArgb(0, 150, 210),  Color.FromArgb(0, 110, 175)),
            VMPowerState.Stopped      => (Color.FromArgb(200,  60, 60), Color.FromArgb(175, 30,  30)),
            VMPowerState.Deallocated  => (Color.FromArgb(160, 160, 160), Color.FromArgb(110, 110, 120)),
            VMPowerState.Stopping     => (Color.FromArgb(220, 140,  0),  Color.FromArgb(185, 110,   0)),
            VMPowerState.Deallocating => (Color.FromArgb(220, 140,  0),  Color.FromArgb(185, 110,   0)),
            _                         => (Color.Gray,                    Color.FromArgb( 96,  96,  96))
        };
        pnlStatusDot.Invalidate();
    }

    private void UpdateRunButtonLabel()
    {
        btnRun.Text      = rbStart.Checked ? "▶  Start VM" : "⏹  Shutdown VM";
        btnRun.BackColor = rbStart.Checked ? Win11Theme.Accent : Win11Theme.Danger;

        // Keep toggle button visual states in sync with selection
        rbStart.BackColor    = rbStart.Checked    ? Win11Theme.Accent  : Color.FromArgb(240, 240, 242);
        rbStart.ForeColor    = rbStart.Checked    ? Color.White        : Color.FromArgb(28, 28, 28);
        rbShutdown.BackColor = rbShutdown.Checked ? Win11Theme.Danger  : Color.FromArgb(240, 240, 242);
        rbShutdown.ForeColor = rbShutdown.Checked ? Color.White        : Color.FromArgb(28, 28, 28);
    }

    private void ClearResourceDropdowns()
    {
        cboResourceGroup.Items.Clear();
        cboResourceGroup.Enabled = false;
        cboVM.Items.Clear();
        cboVM.Enabled = false;
        UpdateVmStatusDisplay(VMPowerState.Unknown);
        lblConnInfo.Text = string.Empty;
    }

    private void ShowProgress(bool visible)
    {
        if (InvokeRequired) { BeginInvoke(() => ShowProgress(visible)); return; }
        progressBar.Visible  = visible;
        tsslProgress.Visible = visible;
    }

    private void SetStatus(string message)
    {
        if (InvokeRequired) { BeginInvoke(() => SetStatus(message)); return; }
        tsslStatus.Text = message;
    }

    private void HandleError(string context, Exception ex)
    {
        _logger.Error(context, ex);
        SetStatus($"Error: {ex.Message}");
        MessageBox.Show($"{context}:\n\n{ex.Message}", "Error",
            MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private IProgress<string> MakeProgress() =>
        new Progress<string>(msg => { _logger.Info(msg); SetStatus(msg); });

    private CancellationToken GetCancellationToken() =>
        _cts?.Token ?? CancellationToken.None;
}
