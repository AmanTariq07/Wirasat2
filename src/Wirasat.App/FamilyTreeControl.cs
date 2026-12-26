using System.Drawing.Drawing2D;
using Wirasat.Core;
using Wirasat.Core.Heirs;

namespace Wirasat.App;

/// <summary>Draws the family with connecting lines. Click a box to see why.</summary>
public sealed class FamilyTreeControl : CanvasControl
{
    private const int BoxWidth = 184;
    private const int BoxHeight = 72;
    private const int Gap = 16;

    private readonly List<(Rectangle Box, RelativeView View)> _boxes = new();
    private readonly List<(Point From, Point To, bool Dashed)> _lines = new();
    private readonly List<(string Text, Point At)> _captions = new();
    private IReadOnlyList<RelativeView> _views = Array.Empty<RelativeView>();
    private Rectangle _deceased;

    public event Action<ComparisonRow>? RelativeClicked;

    public void Display(IReadOnlyList<RelativeView> views)
    {
        _views = views;
        AutoScrollPosition = Point.Empty;
        Rebuild();
    }

    private List<RelativeView> Of(FamilyBranch branch) => _views.Where(v => v.Row.Branch == branch).ToList();

    protected override Size Arrange()
    {
        _boxes.Clear();
        _lines.Clear();
        _captions.Clear();
        if (_views.Count == 0) return Size.Empty;

        int width = Math.Max(ContentWidth, 3 * BoxWidth + 8 * Gap);
        int middle = width / 2;
        int y = 14;

        var parents = Of(FamilyBranch.Parent);
        if (parents.Count > 0)
        {
            Caption("Parents", y);
            Place(parents, middle, y);
            y += BoxHeight + 40;
        }

        var siblings = Of(FamilyBranch.Sibling);
        var spouses = Of(FamilyBranch.Spouse);
        int side = Math.Max(1, Math.Max(siblings.Count, spouses.Count));
        int bandHeight = side * (BoxHeight + 10) - 10;
        _deceased = new Rectangle(middle - BoxWidth / 2, y + (bandHeight - BoxHeight) / 2, BoxWidth, BoxHeight);
        var centre = Middle(_deceased);

        foreach (var (box, _) in _boxes) Elbow(BottomCentre(box), new Point(centre.X, _deceased.Top), false);
        PlaceColumn(siblings, _deceased.Left - 56 - BoxWidth, y, centre, true);
        PlaceColumn(spouses, _deceased.Right + 56, y, centre, false);
        y += bandHeight + 40;

        int trunkStart = _deceased.Bottom;
        y = PlaceDescendants(Of(FamilyBranch.Child), "Children", width, y, trunkStart, false);
        y = PlaceDescendants(Of(FamilyBranch.Grandchild), "Grandchildren", width, y, trunkStart, true);

        return new Size(width, y);
    }

    private void Caption(string text, int y) => _captions.Add((text, new Point(14, y)));

    private void Place(List<RelativeView> views, int middle, int y)
    {
        int total = views.Count * BoxWidth + (views.Count - 1) * Gap;
        int x = middle - total / 2;
        foreach (var view in views)
        {
            _boxes.Add((new Rectangle(x, y, BoxWidth, BoxHeight), view));
            x += BoxWidth + Gap;
        }
    }

    private void PlaceColumn(List<RelativeView> views, int x, int y, Point centre, bool left)
    {
        foreach (var view in views)
        {
            var box = new Rectangle(x, y, BoxWidth, BoxHeight);
            _boxes.Add((box, view));
            var edge = new Point(left ? box.Right : box.Left, Middle(box).Y);
            Sideways(new Point(left ? _deceased.Left : _deceased.Right, centre.Y), edge);
            y += BoxHeight + 10;
        }
    }

    private int PlaceDescendants(List<RelativeView> views, string caption, int width, int y, int trunkStart, bool dashed)
    {
        if (views.Count == 0) return y;
        Caption(caption, y);
        int perRow = Math.Max(1, (width - 2 * Gap) / (BoxWidth + Gap));
        foreach (var chunk in views.Chunk(perRow))
        {
            var row = chunk.ToList();
            Place(row, width / 2, y);
            foreach (var (box, _) in _boxes.TakeLast(row.Count))
                Elbow(new Point(width / 2, trunkStart), new Point(Middle(box).X, box.Top), dashed);
            y += BoxHeight + 40;
        }
        return y;
    }

    /// <summary>A right-angled connector: across, down, then across.</summary>
    private void Sideways(Point from, Point to)
    {
        int bend = (from.X + to.X) / 2;
        _lines.Add((from, new Point(bend, from.Y), false));
        _lines.Add((new Point(bend, from.Y), new Point(bend, to.Y), false));
        _lines.Add((new Point(bend, to.Y), to, false));
    }

    /// <summary>A right-angled connector: down, across, then down.</summary>
    private void Elbow(Point from, Point to, bool dashed)
    {
        if (Math.Abs(from.Y - to.Y) < 2)
        {
            _lines.Add((from, to, dashed));
            return;
        }
        int bend = to.Y - 18;
        _lines.Add((from, new Point(from.X, bend), dashed));
        _lines.Add((new Point(from.X, bend), new Point(to.X, bend), dashed));
        _lines.Add((new Point(to.X, bend), to, dashed));
    }

    protected override void Draw(Graphics g)
    {
        if (_views.Count == 0) return;

        using (var solid = new Pen(Color.FromArgb(160, 172, 184), 1.6f))
        using (var dashed = new Pen(Color.FromArgb(160, 172, 184), 1.6f) { DashStyle = DashStyle.Dash })
        {
            foreach (var line in _lines) g.DrawLine(line.Dashed ? dashed : solid, line.From, line.To);
        }

        foreach (var (text, at) in _captions)
            Theme.Text(g, text, Theme.Small, Theme.Muted, new RectangleF(at.X, at.Y, 140, 18));

        Theme.FillCard(g, _deceased, Theme.Primary, Theme.Primary);
        Theme.Text(g, "The deceased", Theme.Heading, Color.White, _deceased,
            StringAlignment.Center, StringAlignment.Center);

        foreach (var (box, view) in _boxes)
        {
            bool inherits = view.Cell.Inherits;
            Theme.FillCard(g, box, inherits ? Theme.Card : Color.FromArgb(232, 234, 237),
                inherits ? view.Color : Theme.Line, inherits ? 2f : 1f);
            using (var band = new SolidBrush(view.Color)) g.FillRectangle(band, box.X + 10, box.Y + 27, box.Width - 20, 2);
            Theme.Text(g, view.Title, Theme.Bold, Theme.Ink, new RectangleF(box.X, box.Y + 6, box.Width, 20),
                StringAlignment.Center);
            string detail = inherits
                ? $"{view.Cell.PerPerson}{(view.Row.Count > 1 ? " each" : "")}\n{Theme.Rupees(view.Cell.AmountEach)}"
                : "Excluded";
            Theme.Text(g, detail, Theme.Body, inherits ? Theme.Ink : Theme.Danger,
                new RectangleF(box.X, box.Y + 32, box.Width, 38), StringAlignment.Center, StringAlignment.Center);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var point = ToContent(e.Location);
        Cursor = _boxes.Any(b => b.Box.Contains(point)) ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        var point = ToContent(e.Location);
        var hit = _boxes.FirstOrDefault(b => b.Box.Contains(point));
        if (hit.View is not null) RelativeClicked?.Invoke(hit.View.Row);
    }

    private static Point Middle(Rectangle r) => new(r.X + r.Width / 2, r.Y + r.Height / 2);
    private static Point BottomCentre(Rectangle r) => new(r.X + r.Width / 2, r.Bottom);
}
