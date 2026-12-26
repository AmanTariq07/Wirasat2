using Wirasat.Core.Heirs;

namespace Wirasat.Core.Rules;

/// <summary>Classical Sunni (Hanafi) rules for the supported relatives.</summary>
public class HanafiRules : IInheritanceRules
{
    public virtual string Name => "Classical Hanafi";

    public virtual Distribution Distribute(Family family)
    {
        family.Validate();
        return Calculate(family);
    }

    /// <summary>The calculation itself, for a family that has already been validated.</summary>
    protected Distribution Calculate(Family family)
    {
        var facts = new FamilyFacts(family);
        RefuseUnsupported(facts);

        var notes = new List<string>();
        var allocations = ShareBalancer.Balance(HeirFactory.Create(facts), facts, notes)
            .SelectMany(a => SplitByLine(a, family))
            .ToList();

        AddDaughtersChildren(family, allocations);
        return new Distribution(Name, allocations, notes);
    }

    private static void RefuseUnsupported(FamilyFacts facts)
    {
        var family = facts.Family;

        if (family.GrandparentAlive && !(family.FatherAlive && family.MotherAlive))
            throw new UnsupportedCaseException(
                "A grandparent may inherit because a parent has died. This program does not calculate grandparents.");

        if (!family.HalfSiblingsAlive) return;

        if (!family.FatherAlive && !facts.HasMaleDescendant)
            throw new UnsupportedCaseException(
                "Half-brothers or half-sisters may inherit here. This program does not calculate them.");

        if (family.MotherAlive && !facts.HasDescendant && facts.SiblingCount < 2)
            throw new UnsupportedCaseException(
                "Half-siblings may change the mother's share here. This program does not count them.");
    }

    /// <summary>Son's children are calculated together, then listed under the son they descend from.</summary>
    private static IEnumerable<Allocation> SplitByLine(Allocation allocation, Family family)
    {
        bool male = allocation.Relation == "Son's son";
        if (!male && allocation.Relation != "Son's daughter")
        {
            yield return allocation;
            yield break;
        }

        for (int i = 0; i < family.PredeceasedChildren.Count; i++)
        {
            var line = family.PredeceasedChildren[i];
            int count = male ? line.Sons : line.Daughters;
            if (line.Gender != Gender.Male || count == 0) continue;

            yield return allocation with
            {
                Relation = $"{allocation.Relation} (line {i + 1})",
                Count = count,
                TotalShare = allocation.TotalShare * new Fraction(count, allocation.Count)
            };
        }
    }

    private static void AddDaughtersChildren(Family family, List<Allocation> allocations)
    {
        const string reason =
            "A daughter's child is a distant relative (dhawu al-arham) and is excluded while closer heirs can take the estate.";

        for (int i = 0; i < family.PredeceasedChildren.Count; i++)
        {
            var line = family.PredeceasedChildren[i];
            if (line.Gender != Gender.Female) continue;

            if (line.Sons > 0)
                allocations.Add(new Allocation($"Daughter's son (line {i + 1})", line.Sons,
                    Fraction.Zero, reason, FamilyBranch.Grandchild));
            if (line.Daughters > 0)
                allocations.Add(new Allocation($"Daughter's daughter (line {i + 1})", line.Daughters,
                    Fraction.Zero, reason, FamilyBranch.Grandchild));
        }
    }
}
