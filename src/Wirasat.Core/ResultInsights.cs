using System.Globalization;

namespace Wirasat.Core;

/// <summary>One line of the "how was this calculated" walkthrough.</summary>
public sealed record CalculationStep(string Title, string Detail, decimal? Amount = null);

/// <summary>Turns a result into facts a screen or report can present directly.</summary>
public static class ResultInsights
{
    /// <summary>Relatives whose share is not the same under the two rule sets.</summary>
    public static IReadOnlyList<ComparisonRow> Differences(CaseResult result)
    {
        if (result.Outcomes.Count < 2) return Array.Empty<ComparisonRow>();

        return result.Compare()
            .Where(r => r.Cells[0] is not null && r.Cells[1] is not null
                        && r.Cells[0]!.PerPerson != r.Cells[1]!.PerPerson)
            .ToList();
    }

    /// <summary>A one-sentence summary of how the rule sets compare for this case.</summary>
    public static string Headline(CaseResult result)
    {
        var failed = result.Outcomes.FirstOrDefault(o => o.Distribution is null);
        if (failed is not null)
            return $"{failed.RulesName} cannot answer this case: {failed.Error}";

        var different = Differences(result);
        if (different.Count == 0)
            return "Both rule sets give the same result for this family.";

        string names = string.Join(", ", different.Select(r => r.Relation));
        string noun = different.Count == 1 ? "relative" : "relatives";
        return $"The two rule sets differ for {different.Count} {noun}: {names}.";
    }

    public static int PeopleInheriting(CaseResult result, int ruleIndex) =>
        result.Compare().Where(r => r.Cells[ruleIndex]?.Inherits == true).Sum(r => r.Count);

    public static int PeopleExcluded(CaseResult result, int ruleIndex) =>
        result.Compare().Where(r => r.Cells[ruleIndex]?.Inherits == false).Sum(r => r.Count);

    /// <summary>The whole calculation, from the assets down to each share.</summary>
    public static IReadOnlyList<CalculationStep> Steps(CaseResult result, int ruleIndex)
    {
        var estate = result.Case.Estate;
        var steps = new List<CalculationStep>
        {
            new("Total assets", "Everything the person left behind.", estate.Assets),
            new("Funeral costs", "Paid first.", estate.FuneralExpenses),
            new("Debts", "Paid before any will or heir.", estate.Debts),
            new("Will", result.Estate.Warning ?? "Gifts to non-heirs, up to one third unless the heirs approve more.",
                result.Estate.BequestPaid),
            new("Shared among the heirs", "What is left after the three payments above.", result.Estate.Distributable)
        };

        var outcome = result.Outcomes[ruleIndex];
        if (outcome.Distribution is null)
        {
            steps.Add(new CalculationStep("No answer", outcome.Error ?? "This case is not supported."));
            return steps;
        }

        var allocations = outcome.Distribution.Allocations;
        foreach (var excluded in allocations.Where(a => !a.Inherits))
            steps.Add(new CalculationStep($"Excluded: {excluded.Relation}", excluded.Reason));

        foreach (var share in allocations.Where(a => a.Inherits))
        {
            string people = share.Count > 1 ? $" (x{share.Count})" : "";
            steps.Add(new CalculationStep(
                $"{share.Relation}{people}: {share.TotalShare}",
                share.Reason,
                Math.Round(share.TotalShare.Of(result.Estate.Distributable), 2)));
        }

        foreach (var note in outcome.Distribution.Notes)
            steps.Add(new CalculationStep("Adjustment", note));

        var total = allocations.Aggregate(Fraction.Zero, (sum, a) => sum + a.TotalShare);
        steps.Add(new CalculationStep("Check",
            string.Format(CultureInfo.InvariantCulture, "All shares add up to {0}.", total)));
        return steps;
    }
}
