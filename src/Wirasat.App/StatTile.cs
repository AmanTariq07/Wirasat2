namespace Wirasat.App;

/// <summary>A headline figure with a coloured marker.</summary>
public sealed class StatTile : Control
{
    private readonly string _label;
    private readonly Color _marker;
    private string _value = "-";

    public StatTile(string label, Color marker)
    {
        _label = label;
        _marker = marker;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Page;
        Dock = DockStyle.Fill;
        Margin = new Padding(6, 8, 6, 4);
    }

    public void Display(string value)
    {
        _value = value;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        Theme.Smooth(g);
        Theme.FillCard(g, new RectangleF(0, 0, Width - 1, Height - 1), Theme.Card, Theme.Line);
        using var brush = new SolidBrush(_marker);
        g.FillRectangle(brush, 10, 14, 4, Height - 28);
        Theme.Text(g, _label, Theme.Small, Theme.Muted, new RectangleF(22, 10, Width - 28, 18));
        Theme.Text(g, _value, Theme.Big, Theme.Ink, new RectangleF(20, 30, Width - 24, 34));
    }
}
