namespace AzureVMControl.Forms;

partial class ConfigurationForm
{
    private System.ComponentModel.IContainer components = null;

    // Header
    private Panel pnlHeader;
    private Label lblFormTitle;

    // Body — two-column layout
    private TableLayoutPanel tblBody;

    // Left: Profile list
    private GroupBox grpProfiles;
    private ListBox lstProfiles;
    private FlowLayoutPanel flpListButtons;
    private Button btnAddProfile;
    private Button btnEditProfile;
    private Button btnDeleteProfile;

    // Right: Editor container
    private GroupBox grpDetails;
    private Panel pnlDetailsContainer;

    // Right — placeholder
    private Panel pnlNoProfile;
    private Label lblNoProfile;

    // Right — editor panel
    private Panel pnlEditor;
    private TableLayoutPanel tblEditor;
    private Label lblName;
    private TextBox txtName;
    private Label lblTenantId;
    private TextBox txtTenantId;
    private Label lblSubscriptionId;
    private TextBox txtSubscriptionId;
    private Label lblClientId;
    private TextBox txtClientId;
    private Label lblClientSecret;
    private TextBox txtClientSecret;
    private Label lblEnvironment;
    private ComboBox cboEnvironment;
    private Panel pnlEditorActions;
    private Button btnSaveProfile;
    private Button btnCancelEdit;
    private Button btnTestConnection;
    private Panel pnlTestResult;
    private Label lblTestResult;

    // Footer
    private Panel pnlFooter;
    private Button btnGoogleSync;
    private Button btnSaveAll;
    private Button btnCloseDialog;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null) components.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        this.components = new System.ComponentModel.Container();
        this.SuspendLayout();

        // ── Form ──────────────────────────────────────────────────────────────
        this.Text            = "Tenant Profile Configuration";
        this.Size            = new Size(1400, 800);
        this.MinimumSize     = new Size(1000, 700);
        this.StartPosition   = FormStartPosition.CenterParent;
        this.Font            = new Font("Segoe UI Variable Text", 9F);
        this.BackColor       = Color.FromArgb(243, 243, 243);
        this.FormBorderStyle = FormBorderStyle.Sizable;

        // ── Main TableLayout (header | body | footer) ─────────────────────────
        var tblMain = new TableLayoutPanel
        {
            Dock        = DockStyle.Fill,
            ColumnCount = 1,
            RowCount    = 3
        };
        tblMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));  // header
        tblMain.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // body
        tblMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));  // footer
        this.Controls.Add(tblMain);

        // ── Header ────────────────────────────────────────────────────────────
        pnlHeader = new Panel
        {
            Dock      = DockStyle.Fill,
            BackColor = Color.FromArgb(0, 103, 192),
            Padding   = new Padding(18, 0, 0, 0)
        };
        lblFormTitle = new Label
        {
            Text      = "Tenant Profile Configuration",
            Font      = new Font("Segoe UI Variable Display", 13F, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize  = true,
            Location  = new Point(18, 13)
        };
        pnlHeader.Controls.Add(lblFormTitle);
        tblMain.Controls.Add(pnlHeader, 0, 0);

        // ── Body ──────────────────────────────────────────────────────────────
        tblBody = new TableLayoutPanel
        {
            Dock        = DockStyle.Fill,
            ColumnCount = 2,
            RowCount    = 1,
            Padding     = new Padding(12, 10, 12, 6)
        };
        tblBody.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 280));
        tblBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tblBody.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tblMain.Controls.Add(tblBody, 0, 1);

        // ── LEFT: Profile list ────────────────────────────────────────────────
        grpProfiles = MakeGroupBox("Profiles");

        var leftTbl = new TableLayoutPanel
        {
            Dock        = DockStyle.Fill,
            ColumnCount = 1,
            RowCount    = 2
        };
        leftTbl.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        leftTbl.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));

        lstProfiles = new ListBox
        {
            Dock        = DockStyle.Fill,
            Font        = new Font("Segoe UI Variable Text", 9.5F),
            BorderStyle = BorderStyle.FixedSingle,
            BackColor   = Color.White
        };
        leftTbl.Controls.Add(lstProfiles, 0, 0);

        flpListButtons = new FlowLayoutPanel
        {
            Dock          = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            Padding       = new Padding(0, 3, 0, 0)
        };
        btnAddProfile    = MakeSmallBtn("+ Add",  Color.FromArgb(0, 103, 192), Color.White,           68);
        btnEditProfile   = MakeSmallBtn("✎ Edit", Color.FromArgb(240, 240, 240), Color.FromArgb(28, 28, 28), 62);
        btnDeleteProfile = MakeSmallBtn("🗑",     Color.FromArgb(240, 240, 240), Color.FromArgb(196, 43, 28), 38);

        // FlatAppearance border for secondary buttons
        btnEditProfile.FlatAppearance.BorderColor   = Color.FromArgb(229, 229, 229);
        btnDeleteProfile.FlatAppearance.BorderColor = Color.FromArgb(229, 229, 229);

        flpListButtons.Controls.Add(btnAddProfile);
        flpListButtons.Controls.Add(btnEditProfile);
        flpListButtons.Controls.Add(btnDeleteProfile);
        leftTbl.Controls.Add(flpListButtons, 0, 1);

        grpProfiles.Controls.Add(leftTbl);
        tblBody.Controls.Add(grpProfiles, 0, 0);

        // ── RIGHT: Profile editor ─────────────────────────────────────────────
        grpDetails = MakeGroupBox("Profile Details");

        pnlDetailsContainer = new Panel { Dock = DockStyle.Fill };
        grpDetails.Controls.Add(pnlDetailsContainer);
        tblBody.Controls.Add(grpDetails, 1, 0);

        // ── No-profile placeholder ─────────────────────────────────────────────
        pnlNoProfile = new Panel { Visible = true };
        lblNoProfile = new Label
        {
            Text      = "Select a profile to view its details,\nor click \"+ Add\" to create a new one.",
            Font      = new Font("Segoe UI Variable Text", 10F),
            ForeColor = Color.FromArgb(160, 160, 160),
            TextAlign = ContentAlignment.MiddleCenter,
            Dock      = DockStyle.Fill
        };
        pnlNoProfile.Controls.Add(lblNoProfile);
        pnlDetailsContainer.Controls.Add(pnlNoProfile);

        // ── Editor panel ───────────────────────────────────────────────────────
        pnlEditor = new Panel { Visible = false };

        tblEditor = new TableLayoutPanel
        {
            Dock        = DockStyle.Fill,
            ColumnCount = 2,
            RowCount    = 9
        };
        tblEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        tblEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 6; i++)
            tblEditor.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        tblEditor.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));  // editor action btns
        tblEditor.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));  // test connection
        tblEditor.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // test result

        (lblName,           txtName)           = AddFieldRow(tblEditor, "Profile Name:",    0, false);
        (lblTenantId,       txtTenantId)       = AddFieldRow(tblEditor, "Tenant ID:",       1, false);
        (lblSubscriptionId, txtSubscriptionId) = AddFieldRow(tblEditor, "Subscription ID:", 2, false);
        (lblClientId,       txtClientId)       = AddFieldRow(tblEditor, "Client ID:",       3, false);
        (lblClientSecret,   txtClientSecret)   = AddFieldRow(tblEditor, "Client Secret:",   4, true);

        // Environment row
        lblEnvironment = MakeLabel("Environment:");
        cboEnvironment = new ComboBox
        {
            Dock          = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Margin        = new Padding(0, 6, 4, 4),
            Font          = new Font("Segoe UI Variable Text", 9F)
        };
        cboEnvironment.Items.AddRange(new object[] { "Global", "Government", "China" });
        cboEnvironment.SelectedIndex = 0;
        tblEditor.Controls.Add(lblEnvironment, 0, 5);
        tblEditor.Controls.Add(cboEnvironment, 1, 5);

        // Save Profile / Cancel Edit (row 6)
        pnlEditorActions = new Panel { Dock = DockStyle.Fill };
        btnSaveProfile = new Button
        {
            Text      = "Save Profile",
            Width     = 112,
            Height    = 34,
            Location  = new Point(0, 5),
            BackColor = Color.FromArgb(0, 103, 192),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font      = new Font("Segoe UI Variable Text", 9F, FontStyle.Bold),
            Cursor    = Cursors.Hand
        };
        btnSaveProfile.FlatAppearance.BorderSize = 0;

        btnCancelEdit = new Button
        {
            Text      = "Cancel",
            Width     = 80,
            Height    = 34,
            Location  = new Point(120, 5),
            BackColor = Color.FromArgb(240, 240, 240),
            ForeColor = Color.FromArgb(28, 28, 28),
            FlatStyle = FlatStyle.Flat,
            Font      = new Font("Segoe UI Variable Text", 9F),
            Cursor    = Cursors.Hand
        };
        btnCancelEdit.FlatAppearance.BorderColor = Color.FromArgb(229, 229, 229);

        pnlEditorActions.Controls.Add(btnSaveProfile);
        pnlEditorActions.Controls.Add(btnCancelEdit);
        tblEditor.Controls.Add(pnlEditorActions, 0, 6);
        tblEditor.SetColumnSpan(pnlEditorActions, 2);

        // Test Connection (row 7)
        btnTestConnection = new Button
        {
            Text      = "⚡  Test Connection",
            Width     = 165,
            Height    = 30,
            Margin    = new Padding(160, 3, 0, 0),
            Dock      = DockStyle.Left,
            BackColor = Color.FromArgb(240, 240, 240),
            ForeColor = Color.FromArgb(28, 28, 28),
            FlatStyle = FlatStyle.Flat,
            Font      = new Font("Segoe UI Variable Text", 9F),
            Cursor    = Cursors.Hand
        };
        btnTestConnection.FlatAppearance.BorderColor = Color.FromArgb(229, 229, 229);
        tblEditor.Controls.Add(btnTestConnection, 0, 7);
        tblEditor.SetColumnSpan(btnTestConnection, 2);

        // Test result (row 8)
        pnlTestResult = new Panel
        {
            Dock      = DockStyle.Fill,
            BackColor = Color.Transparent,
            Padding   = new Padding(2),
            Visible   = false
        };
        lblTestResult = new Label
        {
            Dock      = DockStyle.Fill,
            AutoSize  = false,
            Font      = new Font("Consolas", 8.5F),
            Padding   = new Padding(8, 6, 8, 6),
            TextAlign = ContentAlignment.TopLeft
        };
        pnlTestResult.Controls.Add(lblTestResult);
        tblEditor.Controls.Add(pnlTestResult, 0, 8);
        tblEditor.SetColumnSpan(pnlTestResult, 2);

        pnlEditor.Controls.Add(tblEditor);
        pnlDetailsContainer.Controls.Add(pnlEditor);

        // ── Footer ────────────────────────────────────────────────────────────
        pnlFooter = new Panel
        {
            Dock      = DockStyle.Fill,
            BackColor = Color.FromArgb(237, 237, 237),
            Padding   = new Padding(10, 10, 12, 10)
        };

        // Google Sync button (left-aligned)
        btnGoogleSync = new Button
        {
            Text      = "☁  Sync with Google",
            Width     = 160,
            Height    = 34,
            Anchor    = AnchorStyles.Left | AnchorStyles.Top,
            Location  = new Point(10, 10),
            BackColor = Color.FromArgb(66, 133, 244),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font      = new Font("Segoe UI Variable Text", 9F),
            Cursor    = Cursors.Hand
        };
        btnGoogleSync.FlatAppearance.BorderSize = 0;

        // Save Changes + Close (right-aligned)
        btnSaveAll = new Button
        {
            Text      = "Save Changes",
            Width     = 128,
            Height    = 34,
            Anchor    = AnchorStyles.Right | AnchorStyles.Top,
            BackColor = Color.FromArgb(0, 135, 68),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font      = new Font("Segoe UI Variable Text", 9.5F, FontStyle.Bold),
            Cursor    = Cursors.Hand
        };
        btnSaveAll.FlatAppearance.BorderSize = 0;

        btnCloseDialog = new Button
        {
            Text      = "Close",
            Width     = 88,
            Height    = 34,
            Anchor    = AnchorStyles.Right | AnchorStyles.Top,
            BackColor = Color.FromArgb(240, 240, 240),
            ForeColor = Color.FromArgb(28, 28, 28),
            FlatStyle = FlatStyle.Flat,
            Font      = new Font("Segoe UI Variable Text", 9.5F),
            Cursor    = Cursors.Hand
        };
        btnCloseDialog.FlatAppearance.BorderColor = Color.FromArgb(229, 229, 229);

        pnlFooter.Controls.Add(btnGoogleSync);
        pnlFooter.Controls.Add(btnSaveAll);
        pnlFooter.Controls.Add(btnCloseDialog);
        tblMain.Controls.Add(pnlFooter, 0, 2);

        pnlFooter.SizeChanged += (_, _) => PositionFooterButtons();

        this.ResumeLayout(false);
        this.PerformLayout();
    }

    // ── Layout helpers ─────────────────────────────────────────────────────────

    private void PositionFooterButtons()
    {
        int right = pnlFooter.ClientSize.Width - 12;
        int top   = (pnlFooter.ClientSize.Height - btnCloseDialog.Height) / 2;

        btnCloseDialog.Location = new Point(right - btnCloseDialog.Width, top);
        btnSaveAll.Location     = new Point(btnCloseDialog.Left - btnSaveAll.Width - 8, top);
    }

    private static GroupBox MakeGroupBox(string text) =>
        new GroupBox
        {
            Text      = text,
            Dock      = DockStyle.Fill,
            Font      = new Font("Segoe UI Variable Text", 9F, FontStyle.Bold),
            ForeColor = Color.FromArgb(96, 96, 96),
            Padding   = new Padding(6)
        };

    private static Button MakeSmallBtn(string text, Color back, Color fore, int width) =>
        new Button
        {
            Text      = text,
            Width     = width,
            Height    = 28,
            BackColor = back,
            ForeColor = fore,
            FlatStyle = FlatStyle.Flat,
            Font      = new Font("Segoe UI Variable Text", 8.5F),
            Cursor    = Cursors.Hand,
            Margin    = new Padding(0, 0, 4, 0)
        };

    private static Label MakeLabel(string text) =>
        new Label
        {
            Text      = text,
            Dock      = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
            Padding   = new Padding(0, 0, 8, 0),
            Font      = new Font("Segoe UI Variable Text", 9F),
            ForeColor = Color.FromArgb(64, 64, 64)
        };

    private static (Label, TextBox) AddFieldRow(
        TableLayoutPanel table, string labelText, int row, bool isPassword)
    {
        var lbl = MakeLabel(labelText);
        var txt = new TextBox
        {
            Dock         = DockStyle.Fill,
            Font         = new Font("Segoe UI Variable Text", 9F),
            Margin       = new Padding(0, 6, 6, 4),
            PasswordChar = isPassword ? '●' : '\0',
            BackColor    = Color.White
        };
        table.Controls.Add(lbl, 0, row);
        table.Controls.Add(txt, 1, row);
        return (lbl, txt);
    }
}
