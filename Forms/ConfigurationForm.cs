using System.Security.Cryptography;
using AzureVMControl.Configuration;
using AzureVMControl.Helpers;
using AzureVMControl.Models;
using AzureVMControl.Security;
using AzureVMControl.Services;

namespace AzureVMControl.Forms;

/// <summary>
/// Modal dialog for managing Azure tenant profiles.
/// Maintains a working copy of profiles; changes are only written to disk when
/// "Save Changes" is clicked.
///
/// Modes:
///   View   — profile selected in list → fields shown read-only, no Save button
///   Edit   — Edit clicked → fields editable, Save Profile / Cancel shown
///   Add    — Add clicked → empty editable form
///   None   — nothing selected → placeholder shown
/// </summary>
public partial class ConfigurationForm : Form
{
    private readonly ConfigurationService     _configService;
    private readonly AzureAuthenticationService _authService;
    private readonly GoogleSyncService         _googleSync;

    // Working copy — not flushed until Save Changes
    private List<TenantConfiguration> _workingProfiles = new();
    private TenantConfiguration? _editingProfile;
    private bool _isAddMode;
    private bool _isViewMode;   // true: displaying profile read-only (no edit in progress)

    public ConfigurationForm(
        ConfigurationService configService,
        AzureAuthenticationService authService,
        GoogleSyncService googleSync)
    {
        _configService = configService;
        _authService   = authService;
        _googleSync    = googleSync;

        InitializeComponent();
        Win11Theme.Apply(this);
        ApplyWin11ButtonStyles();
        WireEvents();
        LoadProfiles();
    }

    // ── Initialisation ────────────────────────────────────────────────────────

    private void ApplyWin11ButtonStyles()
    {
        Win11Theme.WirePrimaryHover(btnAddProfile,  Win11Theme.Accent,   Win11Theme.AccentHover);
        Win11Theme.WireSecondaryHover(btnEditProfile);
        Win11Theme.WireSecondaryHover(btnDeleteProfile);
        Win11Theme.WirePrimaryHover(btnSaveProfile, Win11Theme.Accent,   Win11Theme.AccentHover);
        Win11Theme.WireSecondaryHover(btnCancelEdit);
        Win11Theme.WireSecondaryHover(btnTestConnection);
        Win11Theme.WirePrimaryHover(btnSaveAll,     Win11Theme.Success,  Win11Theme.SuccessHover);
        Win11Theme.WireSecondaryHover(btnCloseDialog);
        Win11Theme.WirePrimaryHover(btnGoogleSync,  Win11Theme.GoogleBlue, Win11Theme.GoogleHover);
    }

    private void WireEvents()
    {
        lstProfiles.SelectedIndexChanged += OnProfileSelectionChanged;
        btnAddProfile.Click    += OnAddClicked;
        btnEditProfile.Click   += OnEditClicked;
        btnDeleteProfile.Click += OnDeleteClicked;
        btnSaveProfile.Click   += OnSaveProfileClicked;
        btnCancelEdit.Click    += OnCancelEditClicked;
        btnTestConnection.Click += OnTestConnectionClicked;
        btnSaveAll.Click       += OnSaveAllClicked;
        btnGoogleSync.Click    += OnGoogleSyncClicked;
        btnCloseDialog.Click   += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

        // Keep both child panels filling the container when it resizes.
        pnlDetailsContainer.SizeChanged += SyncChildPanelBounds;
    }

    private void LoadProfiles()
    {
        _workingProfiles = _configService.Current.Profiles
            .Select(Clone)
            .ToList();
        RefreshList();
        ShowEditorPanel(false);
        UpdateListButtonStates();
    }

    // ── List management ───────────────────────────────────────────────────────

    private void RefreshList()
    {
        var previouslySelected = (lstProfiles.SelectedItem as TenantConfiguration)?.ProfileName;
        lstProfiles.Items.Clear();
        foreach (var p in _workingProfiles)
            lstProfiles.Items.Add(p);

        if (previouslySelected is not null)
        {
            var idx = _workingProfiles.FindIndex(p => p.ProfileName == previouslySelected);
            if (idx >= 0) lstProfiles.SelectedIndex = idx;
        }

        UpdateListButtonStates();
    }

    /// <summary>
    /// Auto-populate the details panel when a profile is selected from the list.
    /// Shows the profile in view (read-only) mode unless an edit is already in progress.
    /// </summary>
    private void OnProfileSelectionChanged(object? sender, EventArgs e)
    {
        UpdateListButtonStates();

        // If we're in the middle of an Add (blank form), don't replace it
        if (_isAddMode) return;

        if (lstProfiles.SelectedItem is TenantConfiguration profile)
            ShowProfileView(profile);
        else
            ShowEditorPanel(false);
    }

    private void OnAddClicked(object? sender, EventArgs e)
    {
        _isAddMode      = true;
        _isViewMode     = false;
        _editingProfile = new TenantConfiguration();
        PopulateEditor(_editingProfile);
        SetEditorReadOnly(false);
        ShowEditorPanel(true);
        grpDetails.Text = "Profile Details — New Profile";
        txtName.Focus();
    }

    private void OnEditClicked(object? sender, EventArgs e)
    {
        // If in view mode, switch the currently displayed profile to edit mode
        TenantConfiguration? target = _isViewMode
            ? lstProfiles.SelectedItem as TenantConfiguration
            : lstProfiles.SelectedItem as TenantConfiguration;

        if (target is null) return;

        _isAddMode      = false;
        _isViewMode     = false;
        _editingProfile = Clone(target);
        PopulateEditor(_editingProfile);
        SetEditorReadOnly(false);
        ShowEditorPanel(true);
        grpDetails.Text = $"Profile Details — Editing \"{target.ProfileName}\"";
        txtName.Focus();
    }

    private void OnDeleteClicked(object? sender, EventArgs e)
    {
        if (lstProfiles.SelectedItem is not TenantConfiguration selected) return;

        var answer = MessageBox.Show(
            $"Delete profile \"{selected.ProfileName}\"?",
            "Confirm Delete",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (answer != DialogResult.Yes) return;

        _workingProfiles.RemoveAll(p => p.ProfileName == selected.ProfileName);
        _isViewMode     = false;
        _editingProfile = null;
        RefreshList();
        ShowEditorPanel(false);
    }

    // ── Editor actions ────────────────────────────────────────────────────────

    private void OnSaveProfileClicked(object? sender, EventArgs e)
    {
        if (!ValidateEditorFields() || _editingProfile is null) return;

        var newName = txtName.Text.Trim();
        var isDuplicate = _workingProfiles.Any(p =>
            p.ProfileName == newName && p != _editingProfile);

        if (_isAddMode && isDuplicate)
        {
            MessageBox.Show(
                $"A profile named \"{newName}\" already exists.",
                "Duplicate Name",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            txtName.Focus();
            return;
        }

        _editingProfile.ProfileName    = newName;
        _editingProfile.TenantId       = txtTenantId.Text.Trim();
        _editingProfile.SubscriptionId = txtSubscriptionId.Text.Trim();
        _editingProfile.ClientId       = txtClientId.Text.Trim();
        _editingProfile.AzureEnvironment =
            cboEnvironment.SelectedItem?.ToString() ?? "Global";

        if (!string.IsNullOrWhiteSpace(txtClientSecret.Text))
            _editingProfile.EncryptedClientSecret =
                EncryptionHelper.Protect(txtClientSecret.Text);

        if (_isAddMode)
        {
            _workingProfiles.Add(_editingProfile);
        }
        else
        {
            var idx = _workingProfiles.FindIndex(p =>
                p.ProfileName == _editingProfile.ProfileName);
            if (idx >= 0)
                _workingProfiles[idx] = _editingProfile;
            else
                _workingProfiles.Add(_editingProfile);
        }

        var savedName   = _editingProfile.ProfileName;
        _isAddMode      = false;
        _isViewMode     = false;
        _editingProfile = null;

        RefreshList();

        // Return to view mode for the saved profile
        var savedIdx = _workingProfiles.FindIndex(p => p.ProfileName == savedName);
        if (savedIdx >= 0)
        {
            lstProfiles.SelectedIndex = savedIdx;
            // SelectedIndexChanged fires ShowProfileView automatically
        }
        else
        {
            ShowEditorPanel(false);
            grpDetails.Text = "Profile Details";
        }
    }

    private void OnCancelEditClicked(object? sender, EventArgs e)
    {
        _isAddMode      = false;
        _isViewMode     = false;
        _editingProfile = null;

        // If a profile is still selected, return to its view mode
        if (lstProfiles.SelectedItem is TenantConfiguration selected)
        {
            ShowProfileView(selected);
        }
        else
        {
            ShowEditorPanel(false);
            grpDetails.Text = "Profile Details";
        }
    }

    private async void OnTestConnectionClicked(object? sender, EventArgs e)
    {
        if (!ValidateEditorFields()) return;

        var testProfile = new TenantConfiguration
        {
            ProfileName    = txtName.Text.Trim(),
            TenantId       = txtTenantId.Text.Trim(),
            SubscriptionId = txtSubscriptionId.Text.Trim(),
            ClientId       = txtClientId.Text.Trim(),
            AzureEnvironment = cboEnvironment.SelectedItem?.ToString() ?? "Global"
        };

        if (!string.IsNullOrWhiteSpace(txtClientSecret.Text))
            testProfile.EncryptedClientSecret =
                EncryptionHelper.Protect(txtClientSecret.Text);
        else if (_editingProfile is not null)
            testProfile.EncryptedClientSecret = _editingProfile.EncryptedClientSecret;

        btnTestConnection.Enabled = false;
        btnTestConnection.Text    = "  Testing...";
        pnlTestResult.Visible     = false;

        var (success, message) = await _authService.TestConnectionAsync(testProfile);

        pnlTestResult.BackColor = success
            ? Color.FromArgb(215, 248, 220)
            : Color.FromArgb(255, 218, 218);
        lblTestResult.ForeColor = success
            ? Color.FromArgb(0, 100, 0)
            : Color.FromArgb(150, 0, 0);
        lblTestResult.Text    = message;
        pnlTestResult.Visible = true;

        btnTestConnection.Enabled = true;
        btnTestConnection.Text    = "⚡  Test Connection";
    }

    // ── Google Sync ───────────────────────────────────────────────────────────

    private async void OnGoogleSyncClicked(object? sender, EventArgs e)
    {
        btnGoogleSync.Enabled = false;
        btnGoogleSync.Text    = "☁  Syncing...";

        // Authenticate if needed — shows in-app WebView2 popup (no system browser)
        if (!_googleSync.IsAuthenticated)
        {
            var (authOk, authMsg) = await _googleSync.AuthenticateAsync(this);
            if (!authOk)
            {
                MessageBox.Show(authMsg, "Google Authentication",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                btnGoogleSync.Enabled = true;
                btnGoogleSync.Text    = "☁  Sync with Google";
                return;
            }
        }

        var (syncOk, merged, syncMsg) = await _googleSync.SyncAsync(_workingProfiles);

        if (syncOk)
        {
            _workingProfiles = merged;
            _isViewMode      = false;
            _editingProfile  = null;
            RefreshList();
            ShowEditorPanel(false);
            grpDetails.Text = "Profile Details";
        }

        MessageBox.Show(syncMsg,
            syncOk ? "Google Sync" : "Google Sync Failed",
            MessageBoxButtons.OK,
            syncOk ? MessageBoxIcon.Information : MessageBoxIcon.Error);

        btnGoogleSync.Enabled = true;
        btnGoogleSync.Text    = "☁  Sync with Google";
    }

    // ── Save / Close ──────────────────────────────────────────────────────────

    private void OnSaveAllClicked(object? sender, EventArgs e)
    {
        var config    = _configService.Current;
        config.Profiles = _workingProfiles;
        _configService.SaveConfig(config);
        DialogResult = DialogResult.OK;
        Close();
    }

    // ── View mode helpers ─────────────────────────────────────────────────────

    /// <summary>Display a profile in read-only view mode (no save button).</summary>
    private void ShowProfileView(TenantConfiguration profile)
    {
        _isViewMode     = true;
        _isAddMode      = false;
        _editingProfile = null;

        PopulateEditor(profile);
        SetEditorReadOnly(true);
        ShowEditorPanel(true);
        grpDetails.Text = $"Profile Details — {profile.ProfileName}";
    }

    /// <summary>Switch the editor panel between read-only view and editable mode.</summary>
    private void SetEditorReadOnly(bool readOnly)
    {
        var bgColor = readOnly ? Win11Theme.ReadOnlyBg : Color.White;

        txtName.ReadOnly           = readOnly;
        txtTenantId.ReadOnly       = readOnly;
        txtSubscriptionId.ReadOnly = readOnly;
        txtClientId.ReadOnly       = readOnly;
        txtClientSecret.ReadOnly   = readOnly;
        cboEnvironment.Enabled     = !readOnly;

        txtName.BackColor           = bgColor;
        txtTenantId.BackColor       = bgColor;
        txtSubscriptionId.BackColor = bgColor;
        txtClientId.BackColor       = bgColor;
        txtClientSecret.BackColor   = bgColor;

        btnSaveProfile.Visible    = !readOnly;
        btnCancelEdit.Text        = readOnly ? "Close" : "Cancel";
        pnlTestResult.Visible     = false;
    }

    // ── UI helpers ────────────────────────────────────────────────────────────

    private void ShowEditorPanel(bool showEditor)
    {
        pnlEditor.Visible    = showEditor;
        pnlNoProfile.Visible = !showEditor;
        SyncChildPanelBounds(null, EventArgs.Empty);
    }

    private void SyncChildPanelBounds(object? sender, EventArgs e)
    {
        var size = pnlDetailsContainer.ClientSize;
        pnlNoProfile.Bounds = new Rectangle(0, 0, size.Width, size.Height);
        pnlEditor.Bounds    = new Rectangle(0, 0, size.Width, size.Height);
    }

    private void PopulateEditor(TenantConfiguration profile)
    {
        txtName.Text           = profile.ProfileName;
        txtTenantId.Text       = profile.TenantId;
        txtSubscriptionId.Text = profile.SubscriptionId;
        txtClientId.Text       = profile.ClientId;
        txtClientSecret.Text   = string.Empty;

        if (!string.IsNullOrEmpty(profile.EncryptedClientSecret))
        {
            try { txtClientSecret.Text = EncryptionHelper.Unprotect(profile.EncryptedClientSecret); }
            catch (CryptographicException) { /* Encrypted by different user — leave blank */ }
        }

        var envIdx = cboEnvironment.Items.IndexOf(profile.AzureEnvironment);
        cboEnvironment.SelectedIndex = envIdx >= 0 ? envIdx : 0;
        pnlTestResult.Visible = false;
    }

    private void UpdateListButtonStates()
    {
        bool has              = lstProfiles.SelectedItem is not null;
        btnEditProfile.Enabled   = has;
        btnDeleteProfile.Enabled = has;
    }

    private bool ValidateEditorFields()
    {
        if (string.IsNullOrWhiteSpace(txtName.Text))
        {
            MessageBox.Show("Profile Name is required.", "Validation",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            txtName.Focus();
            return false;
        }
        if (string.IsNullOrWhiteSpace(txtSubscriptionId.Text))
        {
            MessageBox.Show("Subscription ID is required.", "Validation",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            txtSubscriptionId.Focus();
            return false;
        }
        return true;
    }

    // ── Clone helper ──────────────────────────────────────────────────────────

    private static TenantConfiguration Clone(TenantConfiguration src) => new()
    {
        ProfileName           = src.ProfileName,
        TenantId              = src.TenantId,
        SubscriptionId        = src.SubscriptionId,
        ClientId              = src.ClientId,
        EncryptedClientSecret = src.EncryptedClientSecret,
        AzureEnvironment      = src.AzureEnvironment
    };
}
