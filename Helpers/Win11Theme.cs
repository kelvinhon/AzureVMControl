using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace AzureVMControl.Helpers;

/// <summary>
/// Windows 11 light-mode design tokens and DWM helpers.
/// Call Apply(form) once in each form's constructor (after InitializeComponent) to
/// get rounded window corners on Windows 11 22000+.
/// </summary>
public static class Win11Theme
{
    // ── Palette ────────────────────────────────────────────────────────────────
    public static readonly Color Background    = Color.FromArgb(243, 243, 243);
    public static readonly Color CardBg        = Color.White;
    public static readonly Color Accent        = Color.FromArgb(0, 103, 192);
    public static readonly Color AccentHover   = Color.FromArgb(24, 118, 202);
    public static readonly Color AccentDark    = Color.FromArgb(0, 82, 163);
    public static readonly Color Success       = Color.FromArgb(0, 135, 68);
    public static readonly Color SuccessHover  = Color.FromArgb(0, 155, 78);
    public static readonly Color Danger        = Color.FromArgb(196, 43, 28);
    public static readonly Color DangerHover   = Color.FromArgb(212, 55, 38);
    public static readonly Color GoogleBlue    = Color.FromArgb(66, 133, 244);
    public static readonly Color GoogleHover   = Color.FromArgb(80, 145, 255);
    public static readonly Color TextPrimary   = Color.FromArgb(28, 28, 28);
    public static readonly Color TextSecondary = Color.FromArgb(96, 96, 96);
    public static readonly Color TextMuted     = Color.FromArgb(160, 160, 160);
    public static readonly Color Border        = Color.FromArgb(229, 229, 229);
    public static readonly Color FooterBg      = Color.FromArgb(237, 237, 237);
    public static readonly Color ReadOnlyBg    = Color.FromArgb(246, 246, 246);

    // ── DWM / User32 P/Invoke ─────────────────────────────────────────────────
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWCP_ROUND = 2;

    [DllImport("dwmapi.dll", SetLastError = false, ExactSpelling = true)]
    private static extern int DwmSetWindowAttribute(
        IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    [DllImport("user32.dll", SetLastError = true, ExactSpelling = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    /// <summary>True on Windows 11 Build 22000 or later.</summary>
    public static bool IsWin11 =>
        Environment.OSVersion.Version.Major >= 10 &&
        Environment.OSVersion.Version.Build >= 22000;

    /// <summary>
    /// Apply Win11 rounded corners via DWM (no-op on older Windows).
    /// Call from a form's constructor after InitializeComponent().
    /// </summary>
    public static void Apply(Form form)
    {
        if (!IsWin11) return;
        try
        {
            int val = DWMWCP_ROUND;
            DwmSetWindowAttribute(form.Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref val, sizeof(int));
        }
        catch { /* Ignore: DWM may be unavailable in some environments */ }
    }

    /// <summary>Wire accent-color hover onto a flat button (primary style).</summary>
    public static void WirePrimaryHover(Button btn, Color normal, Color hover)
    {
        btn.BackColor = normal;
        btn.ForeColor = Color.White;
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderSize = 0;
        btn.Cursor = Cursors.Hand;
        btn.MouseEnter += (_, _) => { if (btn.Enabled) btn.BackColor = hover; };
        btn.MouseLeave += (_, _) => btn.BackColor = normal;
    }

    /// <summary>Wire subtle hover onto a flat button (secondary / ghost style).</summary>
    public static void WireSecondaryHover(Button btn)
    {
        var normal   = btn.BackColor;
        var hoverBg  = Color.FromArgb(232, 232, 232);
        var pressBg  = Color.FromArgb(220, 220, 220);
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderColor = Border;
        btn.Cursor = Cursors.Hand;
        btn.MouseEnter += (_, _) => { if (btn.Enabled) btn.BackColor = hoverBg; };
        btn.MouseLeave += (_, _) => btn.BackColor = normal;
        btn.MouseDown  += (_, _) => { if (btn.Enabled) btn.BackColor = pressBg; };
        btn.MouseUp    += (_, _) => btn.BackColor = btn.ClientRectangle.Contains(
            btn.PointToClient(Cursor.Position)) ? hoverBg : normal;
    }

    /// <summary>
    /// Generate a 32×32 Azure-themed VM application icon from GDI+.
    /// The caller owns the returned Icon and must dispose it.
    /// </summary>
    public static Icon CreateAppIcon()
    {
        using var bmp = new Bitmap(32, 32, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;

        // Rounded blue background
        using (var path = GetRoundedPath(new Rectangle(0, 0, 31, 31), 6))
        using (var bg = new SolidBrush(Color.FromArgb(0, 103, 192)))
            g.FillPath(bg, path);

        // Server rectangles
        using (var srv = new SolidBrush(Color.FromArgb(180, 220, 255)))
        {
            g.FillRectangle(srv, 5, 7, 17, 6);
            g.FillRectangle(srv, 5, 17, 17, 6);
        }

        // Status dots
        using (var dot = new SolidBrush(Color.FromArgb(100, 220, 140)))
        {
            g.FillEllipse(dot, 24, 9,  4, 4);
            g.FillEllipse(dot, 24, 19, 4, 4);
        }

        // Highlight lines
        using var pen = new Pen(Color.FromArgb(220, 240, 255), 1);
        g.DrawLine(pen, 7, 10, 18, 10);
        g.DrawLine(pen, 7, 20, 18, 20);

        IntPtr hIcon = bmp.GetHicon();
        try
        {
            using var tmp = Icon.FromHandle(hIcon);
            using var ms  = new MemoryStream();
            tmp.Save(ms);
            ms.Position = 0;
            return new Icon(ms);
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    /// <summary>Create a rounded-rectangle GraphicsPath. Caller must dispose.</summary>
    public static GraphicsPath GetRoundedPath(Rectangle rect, int radius)
    {
        int d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(rect.X,           rect.Y,            d, d, 180,  90);
        path.AddArc(rect.Right - d,   rect.Y,            d, d, 270,  90);
        path.AddArc(rect.Right - d,   rect.Bottom - d,   d, d,   0,  90);
        path.AddArc(rect.X,           rect.Bottom - d,   d, d,  90,  90);
        path.CloseFigure();
        return path;
    }
}
