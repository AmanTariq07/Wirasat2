using Wirasat.Core.Heirs;

namespace Wirasat.Core.Rules;

/// <summary>The result for one relative (or group of identical relatives).</summary>
public sealed record Allocation(string Relation, int Count, Fraction TotalShare, string Reason, FamilyBranch Branch)
{
    public bool Inherits => TotalShare > Fraction.Zero;
    public Fraction PerPerson => TotalShare / new Fraction(Count);
}

public sealed record Distribution(string RulesName, IReadOnlyList<Allocation> Allocations, IReadOnlyList<string> Notes);

/// <summary>A body of law or scholarship that can divide an estate among a family.</summary>
public interface IInheritanceRules
{
    string Name { get; }
    Distribution Distribute(Family family);
}
