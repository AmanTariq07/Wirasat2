using Wirasat.Core.Rules;

namespace Wirasat.Core;

/// <summary>One person's estate and family. This is what gets saved to a file.</summary>
public sealed class InheritanceCase
{
    public string Name { get; set; } = "Untitled case";
    public string Description { get; set; } = "";
    public Family Family { get; set; } = new();
    public Estate Estate { get; set; } = new();
}

/// <summary>The answer from one rule set, or the reason it could not answer.</summary>
public sealed record RuleOutcome(string RulesName, Distribution? Distribution, string? Error);

public sealed record ShareCell(Fraction PerPerson, decimal AmountEach, string Reason, bool Inherits);

/// <summary>One relative compared across rule sets (one cell per rule set; null if that set failed).</summary>
public sealed record ComparisonRow(string Relation, int Count, Heirs.FamilyBranch Branch, IReadOnlyList<ShareCell?> Cells);

public sealed record CaseResult(InheritanceCase Case, EstateSummary Estate, IReadOnlyList<RuleOutcome> Outcomes)
{
    public IReadOnlyList<ComparisonRow> Compare()
    {
        var relations = Outcomes
            .Where(o => o.Distribution is not null)
            .SelectMany(o => o.Distribution!.Allocations)
            .GroupBy(a => a.Relation)
            .Select(g => g.First())
            .ToList();

        return relations.Select(r => new ComparisonRow(r.Relation, r.Count, r.Branch,
            Outcomes.Select(o => CellFor(o, r.Relation)).ToList())).ToList();
    }

    private ShareCell? CellFor(RuleOutcome outcome, string relation)
    {
        var a = outcome.Distribution?.Allocations.FirstOrDefault(x => x.Relation == relation);
        if (a is null) return null;

        decimal each = Math.Round(a.PerPerson.Of(Estate.Distributable), 2);
        return new ShareCell(a.PerPerson, each, a.Reason, a.Inherits);
    }
}

/// <summary>Runs a case through every rule set it was given.</summary>
public sealed class CaseCalculator
{
    private readonly IReadOnlyList<IInheritanceRules> _rules;

    public CaseCalculator(params IInheritanceRules[] rules) =>
        _rules = rules.Length > 0 ? rules : new IInheritanceRules[] { new HanafiRules(), new PakistanLawRules() };

    public CaseResult Calculate(InheritanceCase inheritanceCase)
    {
        inheritanceCase.Family.Validate();
        var estate = inheritanceCase.Estate.Settle();

        var outcomes = _rules.Select(rules =>
        {
            try
            {
                return new RuleOutcome(rules.Name, rules.Distribute(inheritanceCase.Family), null);
            }
            catch (UnsupportedCaseException ex)
            {
                return new RuleOutcome(rules.Name, null, ex.Message);
            }
        }).ToList();

        return new CaseResult(inheritanceCase, estate, outcomes);
    }
}
