namespace AzureVMControl.Forms;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null;

    // ── Header ────────────────────────────────────────────────────────────────
    private Panel pnlHeader;
    private Label lblAppTitle;
    private Label lblAppSubtitle;
    private Button btnSettings;

    // ── Current Connection ────────────────────────────────────────────────────
    private GroupBox grpCurrentConnection;
    private Label lblProfile;
    private ComboBox cboProfile;
    private Panel pnlConnDot;
    private Label lblConnStatus;
    private Label lblConnInfo;

    // ── Resource Selection ────────────────────────────────────────────────────
    private GroupBox grpResources;
    private Label lblResourceGroup;
    private ComboBox cboResourceGroup;
    private Label lblVM;
    private ComboBox cboVM;

    // ── VM Status ─────────────────────────────────────────────────────────────
    private GroupBox grpStatus;
    private Panel pnlStatusDot;
    private Label txtVmStatus;           // Label (was TextBox) — styled as status badge

    // ── VM Action ─────────────────────────────────────────────────────────────
    private GroupBox grpVmAction;
    private RadioButton rbStart;
    private RadioButton rbShutdown;

    // ── Buttons ───────────────────────────────────────────────────────────────
    private Panel pnlButtons;
    private Button btnRun;
    private Button btnRefresh;
    private Button btnClearLog;
    private ProgressBar progressBar;

    // ── Console ───────────────────────────────────────────────────────────────
    private Panel grpConsole;            // Panel (was GroupBox) — owns a dark toolbar header
    public TextBox txtConsole;

    // ── Status strip ──────────────────────────────────────────────────────────
    private StatusStrip statusStrip;
    private ToolStripStatusLabel tsslStatus;
    private ToolStripProgressBar tsslProgress;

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
        this.Text          = "AzureVMControl";
        this.Size          = new Size(1400, 800);
        this.MinimumSize   = new Size(1000, 700);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.Font          = new Font("Segoe UI Variable Text", 9F);
        this.BackColor     = Color.FromArgb(243, 243, 243);

        // ── Root layout ────────────────────────────────────────────────────────
        var tblMain = new TableLayoutPanel
        {
            Dock        = DockStyle.Fill,
            ColumnCount = 1,
            RowCount    = 6,
            Padding     = new Padding(0)
        };
        tblMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));   // header
        tblMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));   // current connection
        tblMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 130));  // resources
        tblMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 104));  // status + action
        tblMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));   // buttons
        tblMain.RowStyles.Add(new RowStyle(SizeType.Percent, 100));   // console
        this.Controls.Add(tblMain);

        // ── Header ────────────────────────────────────────────────────────────
        pnlHeader = new Panel
        {
            Dock      = DockStyle.Fill,
            BackColor = Color.FromArgb(0, 103, 192)
        };

        var tblHdr = new TableLayoutPanel
        {
            Dock        = DockStyle.Fill,
            ColumnCount = 2,
            RowCount    = 1,
            Padding     = new Padding(16, 0, 12, 0)
        };
        tblHdr.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tblHdr.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 124));
        tblHdr.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var flpTitles = new FlowLayoutPanel
        {
            Dock          = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents  = false,
            Padding       = new Padding(0, 8, 0, 0)
        };
        lblAppTitle = new Label
        {
            Text      = "Azure VM Control",
            Font      = new Font("Segoe UI Variable Display", 14F, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize  = true,
            Margin    = new Padding(0, 0, 0, 2)
        };
        lblAppSubtitle = new Label
        {
            Text      = "Virtual Machine Power Management",
            Font      = new Font("Segoe UI Variable Text", 8F),
            ForeColor = Color.FromArgb(180, 210, 245),
            AutoSize  = true,
            Margin    = new Padding(1, 0, 0, 0)
        };
        flpTitles.Controls.Add(lblAppTitle);
        flpTitles.Controls.Add(lblAppSubtitle);
        tblHdr.Controls.Add(flpTitles, 0, 0);

        btnSettings = new Button
        {
            Text      = "⚙  Settings",
            Width     = 300,
            Height    = 32,
            Anchor    = AnchorStyles.Right | AnchorStyles.Top,
            BackColor = Color.FromArgb(40, 130, 210),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font      = new Font("Segoe UI Variable Text", 9F),
            Cursor    = Cursors.Hand,
            Margin    = new Padding(10, 10, 0, 0)
        };
        btnSettings.FlatAppearance.BorderColor = Color.FromArgb(80, 160, 230);
        btnSettings.FlatAppearance.BorderSize  = 1;
        btnSettings.MouseEnter += (_, _) => btnSettings.BackColor = Color.FromArgb(60, 148, 220);
        btnSettings.MouseLeave += (_, _) => btnSettings.BackColor = Color.FromArgb(40, 130, 210);
        tblHdr.Controls.Add(btnSettings, 1, 0);

        pnlHeader.Controls.Add(tblHdr);
        tblMain.Controls.Add(pnlHeader, 0, 0);

        // ── Current Connection ─────────────────────────────────────────────────
        grpCurrentConnection = MakeGroupBox("Current Connection");
        tblMain.Controls.Add(grpCurrentConnection, 0, 1);

        var tblConn = new TableLayoutPanel
        {
            Dock        = DockStyle.Fill,
            ColumnCount = 4,
            RowCount    = 2,
            Padding     = new Padding(10, 2, 10, 2)
        };
        tblConn.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        tblConn.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tblConn.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 22));
        tblConn.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        tblConn.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        tblConn.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        lblProfile = new Label
        {
            Text      = "Profile:",
            Dock      = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
            Padding   = new Padding(0, 0, 8, 0),
            Font      = new Font("Segoe UI Variable Text", 9F),
            ForeColor = Color.FromArgb(64, 64, 64)
        };
        cboProfile = new ComboBox
        {
            Dock          = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font          = new Font("Segoe UI Variable Text", 9.5F),
            Margin        = new Padding(50, 4, 10, 4)
        };
        pnlConnDot = new Panel
        {
            Width     = 14,
            Height    = 14,
            BackColor = Color.FromArgb(180, 180, 180),
            Anchor    = AnchorStyles.None,
            Margin    = new Padding(3, 11, 0, 0)
        };
        pnlConnDot.Paint += (s, e) =>
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var brush = new SolidBrush(pnlConnDot.BackColor);
            e.Graphics.FillEllipse(brush, 1, 1, 12, 12);
            using var highlight = new SolidBrush(Color.FromArgb(50, 255, 255, 255));
            e.Graphics.FillEllipse(highlight, 3, 3, 5, 4);
        };
        lblConnStatus = new Label
        {
            Text      = "Not Connected",
            Dock      = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font      = new Font("Segoe UI Variable Text", 9F, FontStyle.Bold),
            ForeColor = Color.FromArgb(150, 150, 150),
            Padding   = new Padding(6, 0, 0, 0)
        };

        tblConn.Controls.Add(lblProfile,    0, 0);
        tblConn.Controls.Add(cboProfile,    1, 0);
        tblConn.Controls.Add(pnlConnDot,    2, 0);
        tblConn.Controls.Add(lblConnStatus, 3, 0);

        lblConnInfo = new Label
        {
            Dock      = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font      = new Font("Segoe UI Variable Text", 8F),
            ForeColor = Color.FromArgb(120, 120, 120),
            Padding   = new Padding(62, 0, 0, 0),
            Text      = string.Empty
        };
        tblConn.Controls.Add(lblConnInfo, 0, 1);
        tblConn.SetColumnSpan(lblConnInfo, 4);
        grpCurrentConnection.Controls.Add(tblConn);

        // ── Resources ─────────────────────────────────────────────────────────
        grpResources = MakeGroupBox("Select Resources");
        tblMain.Controls.Add(grpResources, 0, 2);

        var tblRes = new TableLayoutPanel
        {
            Dock        = DockStyle.Fill,
            ColumnCount = 2,
            RowCount    = 2,
            Padding     = new Padding(10, 5, 10, 5)
        };
        tblRes.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
        tblRes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tblRes.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        tblRes.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        lblResourceGroup = MakeRightLabel("Resource Group:");
        cboResourceGroup = new ComboBox
        {
            Dock          = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Enabled       = false,
            Margin        = new Padding(50, 5, 0, 3),
            Font          = new Font("Segoe UI Variable Text", 9.5F)
        };
        lblVM = MakeRightLabel("Virtual Machine:");
        cboVM = new ComboBox
        {
            Dock          = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Enabled       = false,
            Margin        = new Padding(50, 3, 0, 5),
            Font          = new Font("Segoe UI Variable Text", 9.5F)
        };

        tblRes.Controls.Add(lblResourceGroup, 0, 0);
        tblRes.Controls.Add(cboResourceGroup, 1, 0);
        tblRes.Controls.Add(lblVM,            0, 1);
        tblRes.Controls.Add(cboVM,            1, 1);
        grpResources.Controls.Add(tblRes);

        // ── Middle row: Status | Action ────────────────────────────────────────
        var tblMiddle = new TableLayoutPanel
        {
            Dock        = DockStyle.Fill,
            ColumnCount = 2,
            RowCount    = 1,
            Padding     = new Padding(10, 0, 10, 0)
        };
        tblMiddle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        tblMiddle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        tblMiddle.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tblMain.Controls.Add(tblMiddle, 0, 3);

        // ── VM Status ─────────────────────────────────────────────────────────
        grpStatus = MakeGroupBox("VM Status");

        var tblStatus = new TableLayoutPanel
        {
            Dock        = DockStyle.Fill,
            ColumnCount = 2,
            RowCount    = 1,
            Padding     = new Padding(12, 0, 8, 6)
        };
        tblStatus.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 28));
        tblStatus.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tblStatus.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        pnlStatusDot = new Panel
        {
            Width     = 18,
            Height    = 18,
            BackColor = Color.FromArgb(180, 180, 180),
            Anchor    = AnchorStyles.None,
            Margin    = new Padding(0, 0, 6, 0)
        };
        pnlStatusDot.Paint += (s, e) =>
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var outer = new SolidBrush(pnlStatusDot.BackColor);
            e.Graphics.FillEllipse(outer, 0, 0, 17, 17);
            // Subtle top-left gloss for depth
            using var gloss = new SolidBrush(Color.FromArgb(55, 255, 255, 255));
            e.Graphics.FillEllipse(gloss, 3, 2, 8, 6);
        };

        txtVmStatus = new Label
        {
            Dock      = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font      = new Font("Segoe UI Variable Text", 12F, FontStyle.Bold),
            ForeColor = Color.FromArgb(96, 96, 96),
            Text      = "Not selected",
            BackColor = Color.Transparent,
            Margin    = new Padding(0)
        };

        tblStatus.Controls.Add(pnlStatusDot, 0, 0);
        tblStatus.Controls.Add(txtVmStatus,  1, 0);
        grpStatus.Controls.Add(tblStatus);
        tblMiddle.Controls.Add(grpStatus, 0, 0);

        // ── VM Action — segmented-control style ────────────────────────────────
        grpVmAction = MakeGroupBox("Action");

        var pnlActionWrap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 10, 12, 8) };
        var flpAction = new FlowLayoutPanel
        {
            Dock          = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents  = false,
            Padding       = new Padding(0)
        };

        rbStart = new RadioButton
        {
            Text        = "▶  Start",
            Appearance  = Appearance.Button,
            FlatStyle   = FlatStyle.Flat,
            Checked     = true,
            Width       = 116,
            Height      = 36,
            BackColor   = Color.FromArgb(0, 103, 192),
            ForeColor   = Color.White,
            Font        = new Font("Segoe UI Variable Text", 9.5F, FontStyle.Bold),
            Cursor      = Cursors.Hand,
            Margin      = new Padding(0),
            TextAlign   = ContentAlignment.MiddleCenter
        };
        rbStart.FlatAppearance.BorderColor      = Color.FromArgb(0, 82, 163);
        rbStart.FlatAppearance.BorderSize       = 1;
        rbStart.FlatAppearance.CheckedBackColor = Color.FromArgb(0, 103, 192);
        rbStart.MouseEnter += (_, _) => rbStart.BackColor = rbStart.Checked
            ? Color.FromArgb(24, 118, 202) : Color.FromArgb(226, 226, 230);
        rbStart.MouseLeave += (_, _) => rbStart.BackColor = rbStart.Checked
            ? Color.FromArgb(0, 103, 192) : Color.FromArgb(240, 240, 242);

        rbShutdown = new RadioButton
        {
            Text        = "⏹  Shutdown",
            Appearance  = Appearance.Button,
            FlatStyle   = FlatStyle.Flat,
            Checked     = false,
            Width       = 132,
            Height      = 36,
            BackColor   = Color.FromArgb(240, 240, 242),
            ForeColor   = Color.FromArgb(28, 28, 28),
            Font        = new Font("Segoe UI Variable Text", 9.5F),
            Cursor      = Cursors.Hand,
            Margin      = new Padding(3, 0, 0, 0),
            TextAlign   = ContentAlignment.MiddleCenter
        };
        rbShutdown.FlatAppearance.BorderColor       = Color.FromArgb(210, 210, 215);
        rbShutdown.FlatAppearance.BorderSize        = 1;
        rbShutdown.FlatAppearance.CheckedBackColor  = Color.FromArgb(196, 43, 28);
        rbShutdown.MouseEnter += (_, _) => rbShutdown.BackColor = rbShutdown.Checked
            ? Color.FromArgb(212, 55, 38) : Color.FromArgb(226, 226, 230);
        rbShutdown.MouseLeave += (_, _) => rbShutdown.BackColor = rbShutdown.Checked
            ? Color.FromArgb(196, 43, 28) : Color.FromArgb(240, 240, 242);

        flpAction.Controls.Add(rbStart);
        flpAction.Controls.Add(rbShutdown);
        pnlActionWrap.Controls.Add(flpAction);
        grpVmAction.Controls.Add(pnlActionWrap);
        tblMiddle.Controls.Add(grpVmAction, 1, 0);

        // ── Button row ─────────────────────────────────────────────────────────
        pnlButtons = new Panel
        {
            Dock      = DockStyle.Fill,
            BackColor = Color.FromArgb(237, 237, 237),
            Padding   = new Padding(12, 7, 12, 7)
        };

        btnRun = new Button
        {
            Text      = "▶  Start VM",
            Width     = 126,
            Height    = 36,
            Location  = new Point(12, 8),
            BackColor = Color.FromArgb(0, 103, 192),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font      = new Font("Segoe UI Variable Text", 9.5F, FontStyle.Bold),
            Cursor    = Cursors.Hand
        };
        btnRun.FlatAppearance.BorderSize = 0;
        btnRun.MouseEnter += (_, _) => { if (btnRun.Enabled) btnRun.BackColor = Color.FromArgb(24, 118, 202); };

        btnRefresh = new Button
        {
            Text      = "↻  Refresh",
            Width     = 100,
            Height    = 36,
            Location  = new Point(146, 8),
            BackColor = Color.FromArgb(240, 240, 240),
            ForeColor = Color.FromArgb(28, 28, 28),
            FlatStyle = FlatStyle.Flat,
            Font      = new Font("Segoe UI Variable Text", 9.5F),
            Cursor    = Cursors.Hand
        };
        btnRefresh.FlatAppearance.BorderColor = Color.FromArgb(229, 229, 229);
        btnRefresh.MouseEnter += (_, _) => btnRefresh.BackColor = Color.FromArgb(232, 232, 232);
        btnRefresh.MouseLeave += (_, _) => btnRefresh.BackColor = Color.FromArgb(240, 240, 240);

        btnClearLog = new Button
        {
            Text      = "Clear Log",
            Width     = 88,
            Height    = 36,
            Location  = new Point(254, 8),
            BackColor = Color.FromArgb(240, 240, 240),
            ForeColor = Color.FromArgb(28, 28, 28),
            FlatStyle = FlatStyle.Flat,
            Font      = new Font("Segoe UI Variable Text", 9.5F),
            Cursor    = Cursors.Hand
        };
        btnClearLog.FlatAppearance.BorderColor = Color.FromArgb(229, 229, 229);
        btnClearLog.MouseEnter += (_, _) => btnClearLog.BackColor = Color.FromArgb(232, 232, 232);
        btnClearLog.MouseLeave += (_, _) => btnClearLog.BackColor = Color.FromArgb(240, 240, 240);

        progressBar = new ProgressBar
        {
            Style    = ProgressBarStyle.Marquee,
            Width    = 200,
            Height   = 20,
            Location = new Point(355, 16),
            Visible  = false
        };

        pnlButtons.Controls.Add(btnRun);
        pnlButtons.Controls.Add(btnRefresh);
        pnlButtons.Controls.Add(btnClearLog);
        pnlButtons.Controls.Add(progressBar);
        tblMain.Controls.Add(pnlButtons, 0, 4);

        // ── Console ────────────────────────────────────────────────────────────
        grpConsole = new Panel
        {
            Dock      = DockStyle.Fill,
            BackColor = Color.FromArgb(18, 18, 24),
            Margin    = new Padding(10, 2, 10, 4)
        };

        // Two-row inner layout: [header toolbar] / [terminal text]
        var tblConsole = new TableLayoutPanel
        {
            Dock        = DockStyle.Fill,
            ColumnCount = 1,
            RowCount    = 2,
            Padding     = new Padding(0),
            Margin      = new Padding(0)
        };
        tblConsole.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));  // toolbar
        tblConsole.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // terminal

        // Terminal toolbar
        var pnlConsoleHeader = new Panel
        {
            Dock      = DockStyle.Fill,
            BackColor = Color.FromArgb(30, 30, 40),
            Padding   = new Padding(0)
        };

        // Traffic-light dots (decorative)
        var pnlDots = new Panel
        {
            Location  = new Point(12, 9),
            Size      = new Size(44, 16),
            BackColor = Color.Transparent
        };
        pnlDots.Paint += (s, e) =>
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var r = new SolidBrush(Color.FromArgb(255, 95,  86));
            using var y = new SolidBrush(Color.FromArgb(255, 189,  46));
            using var g = new SolidBrush(Color.FromArgb( 39, 201,  63));
            e.Graphics.FillEllipse(r, 0,  1, 12, 12);
            e.Graphics.FillEllipse(y, 16, 1, 12, 12);
            e.Graphics.FillEllipse(g, 32, 1, 12, 12);
        };

        var lblConsoleTitle = new Label
        {
            Text      = "Execution Log",
            Font      = new Font("Consolas", 9F),
            ForeColor = Color.FromArgb(160, 170, 200),
            AutoSize  = true,
            Location  = new Point(64, 9),
            BackColor = Color.Transparent
        };

        pnlConsoleHeader.Controls.Add(pnlDots);
        pnlConsoleHeader.Controls.Add(lblConsoleTitle);
        tblConsole.Controls.Add(pnlConsoleHeader, 0, 0);

        // Terminal body
        txtConsole = new TextBox
        {
            Dock        = DockStyle.Fill,
            Multiline   = true,
            ReadOnly    = true,
            ScrollBars  = ScrollBars.Vertical,
            BackColor   = Color.FromArgb(18, 18, 24),
            ForeColor   = Color.FromArgb(212, 212, 212),
            Font        = new Font("Consolas", 9F),
            BorderStyle = BorderStyle.None,
            Padding     = new Padding(6)
        };

        tblConsole.Controls.Add(txtConsole, 0, 1);
        grpConsole.Controls.Add(tblConsole);
        tblMain.Controls.Add(grpConsole, 0, 5);

        // ── Status strip ───────────────────────────────────────────────────────
        statusStrip  = new StatusStrip { BackColor = Color.FromArgb(237, 237, 237) };
        tsslStatus   = new ToolStripStatusLabel("Ready") { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
        tsslProgress = new ToolStripProgressBar { Visible = false, Width = 160 };
        statusStrip.Items.Add(tsslStatus);
        statusStrip.Items.Add(tsslProgress);
        this.Controls.Add(statusStrip);

        this.ResumeLayout(false);
        this.PerformLayout();
    }

    // ── Factory helpers ────────────────────────────────────────────────────────

    private static GroupBox MakeGroupBox(string text) =>
        new GroupBox
        {
            Text      = text,
            Dock      = DockStyle.Fill,
            Font      = new Font("Segoe UI Variable Text", 9F, FontStyle.Bold),
            ForeColor = Color.FromArgb(80, 80, 80),
            Padding   = new Padding(4)
        };

    private static Label MakeRightLabel(string text) =>
        new Label
        {
            Text      = text,
            Dock      = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
            Padding   = new Padding(0, 0, 10, 0),
            Font      = new Font("Segoe UI Variable Text", 9F),
            ForeColor = Color.FromArgb(64, 64, 64)
        };
}
