namespace AzureVMControl.Forms;

partial class GoogleLoginForm
{
    private System.ComponentModel.IContainer components = null;

    private Microsoft.Web.WebView2.WinForms.WebView2 webView;
    private Panel pnlFooter;
    private Label lblStatus;
    private Button btnCancel;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null) components.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        this.components = new System.ComponentModel.Container();
        this.webView    = new Microsoft.Web.WebView2.WinForms.WebView2();
        this.pnlFooter  = new Panel();
        this.lblStatus  = new Label();
        this.btnCancel  = new Button();

        ((System.ComponentModel.ISupportInitialize)(this.webView)).BeginInit();
        this.pnlFooter.SuspendLayout();
        this.SuspendLayout();

        // ── webView ───────────────────────────────────────────────────────────
        this.webView.Dock = DockStyle.Fill;

        // ── lblStatus ─────────────────────────────────────────────────────────
        this.lblStatus.Dock      = DockStyle.Fill;
        this.lblStatus.Text      = "Connecting to Google…";
        this.lblStatus.TextAlign = ContentAlignment.MiddleLeft;
        this.lblStatus.Font      = new Font("Segoe UI Variable Text", 8.5F);
        this.lblStatus.ForeColor = Color.FromArgb(120, 120, 120);
        this.lblStatus.Padding   = new Padding(4, 0, 0, 0);

        // ── btnCancel ─────────────────────────────────────────────────────────
        this.btnCancel.Text      = "Cancel";
        this.btnCancel.Width     = 84;
        this.btnCancel.Height    = 30;
        this.btnCancel.Anchor    = AnchorStyles.Right | AnchorStyles.Top;
        this.btnCancel.BackColor = Color.FromArgb(240, 240, 240);
        this.btnCancel.ForeColor = Color.FromArgb(28, 28, 28);
        this.btnCancel.FlatStyle = FlatStyle.Flat;
        this.btnCancel.Font      = new Font("Segoe UI Variable Text", 9F);
        this.btnCancel.Cursor    = Cursors.Hand;
        this.btnCancel.FlatAppearance.BorderColor = Color.FromArgb(229, 229, 229);

        // ── pnlFooter ─────────────────────────────────────────────────────────
        this.pnlFooter.Dock      = DockStyle.Bottom;
        this.pnlFooter.Height    = 50;
        this.pnlFooter.BackColor = Color.FromArgb(237, 237, 237);
        this.pnlFooter.Padding   = new Padding(10, 9, 10, 9);
        this.pnlFooter.Controls.Add(this.lblStatus);
        this.pnlFooter.Controls.Add(this.btnCancel);
        this.pnlFooter.SizeChanged += (_, _) =>
        {
            this.btnCancel.Location = new Point(
                this.pnlFooter.ClientSize.Width - this.btnCancel.Width - 10,
                (this.pnlFooter.ClientSize.Height - this.btnCancel.Height) / 2);
        };

        // ── Form ──────────────────────────────────────────────────────────────
        this.Text            = "Sign in with Google";
        this.Size            = new Size(1400, 800);
        this.MinimumSize     = new Size(1000, 700);
        this.StartPosition   = FormStartPosition.CenterParent;
        this.MinimizeBox     = false;
        this.MaximizeBox     = false;
        this.Font            = new Font("Segoe UI Variable Text", 9F);
        this.BackColor       = Color.FromArgb(243, 243, 243);
        this.FormBorderStyle = FormBorderStyle.Sizable;

        this.Controls.Add(this.webView);
        this.Controls.Add(this.pnlFooter);

        ((System.ComponentModel.ISupportInitialize)(this.webView)).EndInit();
        this.pnlFooter.ResumeLayout(false);
        this.ResumeLayout(false);
    }
}
