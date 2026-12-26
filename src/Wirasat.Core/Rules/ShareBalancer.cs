using Wirasat.Core.Heirs;

namespace Wirasat.Core.Rules;

/// <summary>Turns each heir's entitlement into final shares that add up to exactly one.</summary>
public static class ShareBalancer
{
    public static IReadOnlyList<Allocation> Balance(
        IReadOnlyList<Heir> heirs, FamilyFacts facts, ICollection<string> notes)
    {
        var decisions = heirs.Select(h => (Heir: h, Decision: h.Decide(facts))).ToList();
        var shares = decisions.ToDictionary(d => d.Heir, d => d.Decision.Fixed);
        var reasons = decisions.ToDictionary(d => d.Heir, d => d.Decision.Reason);
        var fixedTotal = decisions.Aggregate(Fraction.Zero, (sum, d) => sum + d.Decision.Fixed);

        ResidueClass? winner = decisions
            .Where(d => d.Decision.Residue.HasValue)
            .Select(d => d.Decision.Residue)
            .Min();

        if (fixedTotal > Fraction.One)
        {
            foreach (var d in decisions) shares[d.Heir] = d.Decision.Fixed / fixedTotal;
            notes.Add($"'Awl: the fixed shares added up to {fixedTotal}, so each was reduced in the same proportion.");
        }

        var residue = fixedTotal > Fraction.One ? Fraction.Zero : Fraction.One - fixedTotal;

        if (winner.HasValue)
        {
            var group = decisions.Where(d => d.Decision.Residue == winner).Select(d => d.Heir).ToList();
            var totalWeight = new Fraction(group.Sum(h => h.Count * h.HeadWeight));
            foreach (var heir in group)
            {
                shares[heir] += residue * new Fraction(heir.Count * heir.HeadWeight) / totalWeight;
                if (residue == Fraction.Zero && shares[heir] == Fraction.Zero)
                    reasons[heir] += " The fixed shares used the whole estate, so nothing remains.";
            }
            var outranked = decisions.Where(x => x.Decision.Residue.HasValue && x.Decision.Residue != winner);
            foreach (var entry in outranked)
            {
                if (shares[entry.Heir] == Fraction.Zero)
                    reasons[entry.Heir] = "Receives nothing because a closer residuary heir takes the remainder.";
            }
        }
        else if (residue > Fraction.Zero)
        {
            ReturnSurplus(facts, shares, residue, notes);
        }

        return decisions
            .Select(d => new Allocation(d.Heir.Name, d.Heir.Count, shares[d.Heir], reasons[d.Heir], d.Heir.Branch))
            .ToList();
    }

    /// <summary>Radd: a surplus with no residuary returns to the fixed sharers other than the spouse.</summary>
    private static void ReturnSurplus(
        FamilyFacts facts, Dictionary<Heir, Fraction> shares, Fraction residue, ICollection<string> notes)
    {
        if (facts.Family.OtherPaternalRelativesAlive)
            throw new UnsupportedCaseException(
                "Part of the estate would go to a nephew, uncle or cousin. This program does not calculate their shares.");

        var eligible = shares.Where(p => p.Key is not SpouseHeir && p.Value > Fraction.Zero)
                             .Select(p => p.Key).ToList();
        if (eligible.Count == 0)
            throw new UnsupportedCaseException(
                "No supported heir can take the whole remainder. More distant relatives or the state may be involved.");

        var eligibleTotal = eligible.Aggregate(Fraction.Zero, (sum, h) => sum + shares[h]);
        foreach (var heir in eligible)
            shares[heir] += residue * shares[heir] / eligibleTotal;

        notes.Add($"Radd: {residue} was left over and returned to the sharers (not the spouse) in proportion.");
    }
}
