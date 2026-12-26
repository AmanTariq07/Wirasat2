namespace Wirasat.App;

/// <summary>One slice of the chart.</summary>
public sealed record Slice(string Label, double Share, decimal Amount, Color Color);

/// <summary>An animated ring chart of the estate. Hover over a slice to read it.</summary>
public sealed class DonutChart : Control
{
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 15 };
    private IReadOnlyList<Slice> _slices = Array.Empty<Slice>();
    private decimal _total;
    private float _progress = 1f;
    private int _hover = -1;

    public DonutChart()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Card;
        _timer.Tick += (_, _) =>
        {
            _progress = Math.Min(1f, _progress + 0.07f);
            if (_progress >= 1f) _timer.Stop();
            Invalidate();
        };
    }

    public void Display(IReadOnlyList<Slice> slices, decimal total)
    {
        _slices = slices;
        _total = total;
        _hover = -1;
        _progress = 0f;
        _timer.Start();
        Invalidate();
    }

    private RectangleF Ring()
    {
        float size = Math.Max(40, Math.Min(Width, Height) - 36);
        return new RectangleF((Width - size) / 2f, (Height - size) / 2f, size, size);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        Theme.Smooth(g);
        var ring = Ring();

        if (_slices.Count == 0)
        {
            using var empty = new SolidBrush(Theme.Line);
            g.FillEllipse(empty, ring);
        }

        float start = -90f;
        for (int i = 0; i < _slices.Count; i++)
        {
            float sweep = (float)(_slices[i].Share * 360.0) * _progress;
            var area = ring;
            if (i == _hover) area.Inflate(7, 7);
            using var brush = new SolidBrush(_slices[i].Color);
            using var gap = new Pen(Theme.Card, 2);
            g.FillPie(brush, area.X, area.Y, area.Width, area.Height, start, sweep);
            g.DrawPie(gap, area.X, area.Y, area.Width, area.Height, start, sweep);
            start += sweep;
        }

        var hole = ring;
        hole.Inflate(-ring.Width * 0.19f, -ring.Height * 0.19f);
        using (var centre = new SolidBrush(Theme.Card)) g.FillEllipse(centre, hole);

        bool hovering = _hover >= 0 && _hover < _slices.Count;
        string top = hovering ? _slices[_hover].Label : "Estate";
        string middle = Theme.Rupees(hovering ? _slices[_hover].Amount : _total);
        string bottom = hovering ? Theme.Percent(_slices[_hover].Share) : "hover a slice";

        float mid = hole.Y + hole.Height / 2;
        var line = new RectangleF(hole.X, 0, hole.Width, 24);
        line.Y = mid - 38;
        Theme.Text(g, top, Theme.Small, Theme.Muted, line, StringAlignment.Center);
        line.Y = mid - 15;
        line.Height = 30;
        Theme.Text(g, middle, Theme.Heading, Theme.Ink, line, StringAlignment.Center);
        line.Y = mid + 17;
        line.Height = 22;
        Theme.Text(g, bottom, Theme.Small, Theme.Muted, line, StringAlignment.Center);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var ring = Ring();
        double dx = e.X - (ring.X + ring.Width / 2);
        double dy = e.Y - (ring.Y + ring.Height / 2);
        double distance = Math.Sqrt(dx * dx + dy * dy);
        int found = -1;

        if (distance <= ring.Width / 2 && distance >= ring.Width * 0.31)
        {
            // Angle measured clockwise from twelve o'clock, as a fraction of a full turn.
            double turn = (Math.Atan2(dy, dx) * 180 / Math.PI + 90 + 360) % 360 / 360;
            double upTo = 0;
            for (int i = 0; i < _slices.Count && found < 0; i++)
            {
                upTo += _slices[i].Share;
                if (turn <= upTo) found = i;
            }
        }

        if (found == _hover) return;
        _hover = found;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = -1;
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}
