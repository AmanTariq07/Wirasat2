using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;

namespace Wirasat.App;

/// <summary>Colours, fonts and small drawing helpers shared by every screen.</summary>
internal static class Theme
{
    public static readonly Color Primary = Color.FromArgb(15, 76, 70);
    public static readonly Color Accent = Color.FromArgb(20, 132, 112);
    public static readonly Color Gold = Color.FromArgb(214, 158, 46);
    public static readonly Color Page = Color.FromArgb(243, 245, 247);
    public static readonly Color Card = Color.White;
    public static readonly Color Ink = Color.FromArgb(29, 39, 51);
    public static readonly Color Muted = Color.FromArgb(108, 119, 131);
    public static readonly Color Line = Color.FromArgb(222, 227, 232);
    public static readonly Color Danger = Color.FromArgb(176, 52, 52);

    private static readonly Color[] Palette =
    {
        Color.FromArgb(20, 132, 112), Color.FromArgb(214, 158, 46), Color.FromArgb(66, 110, 190),
        Color.FromArgb(190, 80, 110), Color.FromArgb(125, 92, 180), Color.FromArgb(211, 105, 55),
        Color.FromArgb(70, 145, 165), Color.FromArgb(110, 135, 60)
    };

    public static readonly Font Body = new("Segoe UI", 9.5f);
    public static readonly Font Small = new("Segoe UI", 8.5f);
    public static readonly Font Bold = new("Segoe UI", 10f, FontStyle.Bold);
    public static readonly Font Heading = new("Segoe UI", 12f, FontStyle.Bold);
    public static readonly Font Big = new("Segoe UI", 17f, FontStyle.Bold);
    public static readonly Font Title = new("Segoe UI", 20f, FontStyle.Bold);

    public static Color Series(int index) => Palette[index % Palette.Length];

    public static string Rupees(decimal value) => "Rs " + value.ToString("N0", CultureInfo.InvariantCulture);

    public static string Percent(double share) => (share * 100).ToString("0.#", CultureInfo.InvariantCulture) + "%";

    public static void Smooth(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
    }

    public static GraphicsPath Rounded(RectangleF r, float radius)
    {
        float d = Math.Max(1f, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void FillCard(Graphics g, RectangleF r, Color fill, Color border, float borderWidth = 1f)
    {
        using var path = Rounded(r, 10);
        using var brush = new SolidBrush(fill);
        using var pen = new Pen(border, borderWidth);
        g.FillPath(brush, path);
        g.DrawPath(pen, path);
    }

    public static void Text(Graphics g, string text, Font font, Color color, RectangleF area,
        StringAlignment horizontal = StringAlignment.Near, StringAlignment vertical = StringAlignment.Near)
    {
        using var brush = new SolidBrush(color);
        using var format = new StringFormat
        {
            Alignment = horizontal,
            LineAlignment = vertical,
            Trimming = StringTrimming.EllipsisWord
        };
        g.DrawString(text, font, brush, area, format);
    }

    public static Button FlatButton(string text, Color back, Color fore)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            MinimumSize = new Size(86, 32),
            FlatStyle = FlatStyle.Flat,
            BackColor = back,
            ForeColor = fore,
            Cursor = Cursors.Hand,
            Font = Body,
            Margin = new Padding(4, 0, 4, 0)
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }
}
