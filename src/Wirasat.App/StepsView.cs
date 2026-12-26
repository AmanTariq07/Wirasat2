using Wirasat.Core;

namespace Wirasat.App;

/// <summary>A numbered timeline explaining the calculation from assets to shares.</summary>
public sealed class StepsView : CanvasControl
{
    private const int TextLeft = 62;
    private const int AmountWidth = 150;

    private readonly List<(Rectangle Box, CalculationStep Step)> _items = new();
    private IReadOnlyList<CalculationStep> _steps = Array.Empty<CalculationStep>();

    public void Display(IReadOnlyList<CalculationStep> steps)
    {
        _steps = steps;
        AutoScrollPosition = Point.Empty;
        Rebuild();
    }

    protected override Size Arrange()
    {
        _items.Clear();
        if (_steps.Count == 0) return Size.Empty;

        using var g = CreateGraphics();
        int textWidth = Math.Max(160, ContentWidth - TextLeft - AmountWidth - 20);
        int y = 10;
        foreach (var step in _steps)
        {
            int detail = (int)Math.Ceiling(g.MeasureString(step.Detail, Theme.Body, textWidth).Height);
            var box = new Rectangle(10, y, ContentWidth - 20, 40 + detail);
            _items.Add((box, step));
            y = box.Bottom + 8;
        }
        return new Size(0, y);
    }

    protected override void Draw(Graphics g)
    {
        if (_items.Count == 0) return;

        using (var rail = new Pen(Theme.Line, 3))
            g.DrawLine(rail, 36, _items[0].Box.Y + 22, 36, _items[^1].Box.Y + 22);

        for (int i = 0; i < _items.Count; i++)
        {
            var (box, step) = _items[i];
            Theme.FillCard(g, new RectangleF(TextLeft - 10, box.Y, box.Right - TextLeft + 10, box.Height),
                Theme.Card, Theme.Line);

            bool excluded = step.Title.StartsWith("Excluded", StringComparison.Ordinal);
            using (var dot = new SolidBrush(excluded ? Theme.Muted : Theme.Accent))
                g.FillEllipse(dot, 22, box.Y + 8, 28, 28);
            Theme.Text(g, (i + 1).ToString(), Theme.Small, Color.White, new RectangleF(22, box.Y + 8, 28, 28),
                StringAlignment.Center, StringAlignment.Center);

            int textWidth = Math.Max(160, ContentWidth - TextLeft - AmountWidth - 20);
            Theme.Text(g, step.Title, Theme.Bold, Theme.Ink, new RectangleF(TextLeft, box.Y + 7, textWidth, 22));
            Theme.Text(g, step.Detail, Theme.Body, Theme.Muted,
                new RectangleF(TextLeft, box.Y + 30, textWidth, box.Height - 30));

            if (step.Amount is decimal amount)
                Theme.Text(g, Theme.Rupees(amount), Theme.Heading, Theme.Primary,
                    new RectangleF(box.Right - AmountWidth - 12, box.Y, AmountWidth, box.Height),
                    StringAlignment.Far, StringAlignment.Center);
        }
    }
}
