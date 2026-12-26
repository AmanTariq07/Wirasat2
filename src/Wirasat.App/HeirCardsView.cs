using Wirasat.Core;

namespace Wirasat.App;

/// <summary>A card for each relative: share, rupees and a bar. Click a card to see why.</summary>
public sealed class HeirCardsView : CanvasControl
{
    private const int CardHeight = 128;
    private const int Gap = 10;

    private readonly List<(Rectangle Box, RelativeView View)> _cards = new();
    private IReadOnlyList<RelativeView> _views = Array.Empty<RelativeView>();
    private string _selected = "";
    private string _message = "";

    public event Action<ComparisonRow>? RelativeClicked;

    public void Display(IReadOnlyList<RelativeView> views, string selected, string message = "")
    {
        _views = views;
        _selected = selected;
        _message = message;
        AutoScrollPosition = Point.Empty;
        Rebuild();
    }

    public void Highlight(string relation)
    {
        _selected = relation;
        Invalidate();
    }

    protected override Size Arrange()
    {
        _cards.Clear();
        int columns = Math.Max(1, (ContentWidth - Gap) / (200 + Gap));
        int width = (ContentWidth - Gap * (columns + 1)) / columns;

        for (int i = 0; i < _views.Count; i++)
        {
            int x = Gap + i % columns * (width + Gap);
            int y = Gap + i / columns * (CardHeight + Gap);
            _cards.Add((new Rectangle(x, y, width, CardHeight), _views[i]));
        }

        int rows = (_views.Count + columns - 1) / columns;
        return new Size(0, rows * (CardHeight + Gap) + Gap);
    }

    protected override void Draw(Graphics g)
    {
        if (_cards.Count == 0)
        {
            Theme.Text(g, _message, Theme.Heading, Theme.Muted,
                new RectangleF(20, 40, ContentWidth - 40, 200), StringAlignment.Center);
            return;
        }

        foreach (var (box, view) in _cards) DrawCard(g, box, view);
    }

    private void DrawCard(Graphics g, Rectangle box, RelativeView view)
    {
        bool chosen = view.Row.Relation == _selected;
        bool inherits = view.Cell.Inherits;
        Theme.FillCard(g, box, inherits ? Theme.Card : Color.FromArgb(235, 237, 240),
            chosen ? view.Color : Theme.Line, chosen ? 2.5f : 1f);

        // Circle with the relative's initial.
        using (var circle = new SolidBrush(view.Color)) g.FillEllipse(circle, box.X + 12, box.Y + 12, 30, 30);
        Theme.Text(g, view.Row.Relation[..1], Theme.Bold, Color.White,
            new RectangleF(box.X + 12, box.Y + 12, 30, 30), StringAlignment.Center, StringAlignment.Center);
        Theme.Text(g, view.Title, Theme.Bold, Theme.Ink,
            new RectangleF(box.X + 50, box.Y + 12, box.Width - 56, 32), vertical: StringAlignment.Center);

        float left = box.X + 12;
        float width = box.Width - 24;
        if (!inherits)
        {
            Theme.Text(g, "Excluded", Theme.Bold, Theme.Danger, new RectangleF(left, box.Y + 50, width, 20));
            Theme.Text(g, view.Cell.Reason, Theme.Small, Theme.Muted, new RectangleF(left, box.Y + 72, width, 46));
            return;
        }

        string each = view.Row.Count > 1 ? " each" : "";
        Theme.Text(g, Theme.Rupees(view.Cell.AmountEach) + each, Theme.Big, Theme.Ink,
            new RectangleF(left - 2, box.Y + 48, width, 32));
        Theme.Text(g, $"Share: {view.Cell.PerPerson}{each}", Theme.Small, Theme.Muted,
            new RectangleF(left, box.Y + 82, width, 18));
        Theme.Text(g, Theme.Percent(view.GroupShare) + " of estate", Theme.Small, Theme.Muted,
            new RectangleF(left, box.Y + 82, width, 18), StringAlignment.Far);

        var track = new RectangleF(left, box.Y + 108, width, 7);
        using (var path = Theme.Rounded(track, 4))
        using (var back = new SolidBrush(Theme.Line)) g.FillPath(back, path);
        var filled = new RectangleF(left, track.Y, Math.Max(7, (float)(width * view.GroupShare)), track.Height);
        using (var path = Theme.Rounded(filled, 4))
        using (var front = new SolidBrush(view.Color)) g.FillPath(front, path);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var point = ToContent(e.Location);
        Cursor = _cards.Any(c => c.Box.Contains(point)) ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        var point = ToContent(e.Location);
        var hit = _cards.FirstOrDefault(c => c.Box.Contains(point));
        if (hit.View is null) return;
        Highlight(hit.View.Row.Relation);
        RelativeClicked?.Invoke(hit.View.Row);
    }
}
