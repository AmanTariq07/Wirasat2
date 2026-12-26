using Wirasat.Core.Heirs;

namespace Wirasat.Core.Rules;

/// <summary>
/// Hanafi rules as modified by section 4 of the Muslim Family Laws Ordinance 1961:
/// the children of a predeceased son or daughter take the share that parent would
/// have received if alive. Courts have not always read the section the same way;
/// this class follows its plain wording and splits a line's share 2:1.
/// </summary>
public sealed class PakistanLawRules : HanafiRules
{
    public override string Name => "Pakistan law (MFLO s.4)";

    public override Distribution Distribute(Family family)
    {
        family.Validate();

        var lines = family.PredeceasedChildren
            .Select((child, index) => (Child: child, Number: index + 1))
            .Where(l => l.Child.Sons + l.Child.Daughters > 0)
            .ToList();

        // Step 1: calculate as though each represented child were still alive.
        var notional = new Family
        {
            DeceasedGender = family.DeceasedGender,
            HusbandAlive = family.HusbandAlive,
            Wives = family.Wives,
            Sons = family.Sons + lines.Count(l => l.Child.Gender == Gender.Male),
            Daughters = family.Daughters + lines.Count(l => l.Child.Gender == Gender.Female),
            FatherAlive = family.FatherAlive,
            MotherAlive = family.MotherAlive,
            FullBrothers = family.FullBrothers,
            FullSisters = family.FullSisters,
            HalfSiblingsAlive = family.HalfSiblingsAlive,
            GrandparentAlive = family.GrandparentAlive,
            OtherPaternalRelativesAlive = family.OtherPaternalRelativesAlive
        };

        var result = Calculate(notional);

        // Step 2: hand each represented child's share to that child's own children.
        var allocations = new List<Allocation>();
        foreach (var allocation in result.Allocations)
        {
            if (allocation.Relation is not ("Son" or "Daughter"))
            {
                allocations.Add(allocation);
                continue;
            }

            var gender = allocation.Relation == "Son" ? Gender.Male : Gender.Female;
            int living = gender == Gender.Male ? family.Sons : family.Daughters;

            if (living > 0)
                allocations.Add(allocation with
                {
                    Count = living,
                    TotalShare = allocation.PerPerson * new Fraction(living)
                });

            foreach (var line in lines.Where(l => l.Child.Gender == gender))
                allocations.AddRange(SplitAmongGrandchildren(line.Child, line.Number, allocation.PerPerson));
        }

        var notes = result.Notes.ToList();
        if (lines.Count > 0)
            notes.Add("Section 4 applied: each predeceased child's share passes to that child's children.");
        return new Distribution(Name, allocations, notes);
    }

    private static IEnumerable<Allocation> SplitAmongGrandchildren(PredeceasedChild child, int number, Fraction lineShare)
    {
        string parent = child.Gender == Gender.Male ? "Son" : "Daughter";
        var units = new Fraction(child.Sons * 2 + child.Daughters);
        string reason = $"Takes part of the share the predeceased {parent.ToLowerInvariant()} " +
                        $"would have received ({lineShare}), under section 4. A grandson counts as two granddaughters.";

        if (child.Sons > 0)
            yield return new Allocation($"{parent}'s son (line {number})", child.Sons,
                lineShare * new Fraction(child.Sons * 2) / units, reason, FamilyBranch.Grandchild);
        if (child.Daughters > 0)
            yield return new Allocation($"{parent}'s daughter (line {number})", child.Daughters,
                lineShare * new Fraction(child.Daughters) / units, reason, FamilyBranch.Grandchild);
    }
}
