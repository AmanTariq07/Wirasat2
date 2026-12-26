using Wirasat.Core;

namespace Wirasat.App;

/// <summary>What the screens need to draw one relative under the chosen rule set.</summary>
public sealed record RelativeView(ComparisonRow Row, ShareCell Cell, Color Color)
{
    public double GroupShare =>
        (double)Cell.PerPerson.Numerator / Cell.PerPerson.Denominator * Row.Count;

    public decimal GroupAmount => Cell.AmountEach * Row.Count;

    public string Title => Row.Count > 1 ? $"{Row.Relation}  x{Row.Count}" : Row.Relation;

    /// <summary>Inheriting relatives get a colour each; excluded relatives are grey and listed last.</summary>
    public static IReadOnlyList<RelativeView> From(IReadOnlyList<ComparisonRow> rows, int ruleIndex)
    {
        int next = 0;
        return rows
            .Where(r => r.Cells[ruleIndex] is not null)
            .Select(r => new RelativeView(r, r.Cells[ruleIndex]!,
                r.Cells[ruleIndex]!.Inherits ? Theme.Series(next++) : Theme.Muted))
            .ToList()
            .OrderByDescending(v => v.Cell.Inherits)
            .ToList();
    }
}
