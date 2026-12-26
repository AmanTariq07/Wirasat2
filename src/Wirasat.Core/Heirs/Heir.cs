namespace Wirasat.Core.Heirs;

/// <summary>Where a relative sits in the family tree.</summary>
public enum FamilyBranch { Parent, Spouse, Sibling, Child, Grandchild }

/// <summary>Order in which residuary groups take what is left. Lower values come first.</summary>
public enum ResidueClass { Sons = 1, SonsSons = 2, Father = 3, FullBrothers = 4, SistersWithDaughters = 5 }

/// <summary>What one group of heirs is entitled to, before the estate is balanced.</summary>
public sealed record ShareDecision(Fraction Fixed, ResidueClass? Residue, string Reason)
{
    public static ShareDecision FixedShare(Fraction share, string reason) => new(share, null, reason);
    public static ShareDecision Residuary(ResidueClass order, string reason) => new(Fraction.Zero, order, reason);
    public static ShareDecision Excluded(string reason) => new(Fraction.Zero, null, reason);
}

/// <summary>
/// A group of relatives of one kind (for example, all the daughters).
/// <see cref="Decide"/> is a template method: exclusion is checked first,
/// then the subclass works out the share.
/// </summary>
public abstract class Heir
{
    protected Heir(int count) => Count = count;

    public int Count { get; }
    public abstract string Name { get; }
    public abstract FamilyBranch Branch { get; }

    /// <summary>Weight of each person when a residue is split (a male counts as two females).</summary>
    public virtual int HeadWeight => 1;

    protected virtual IEnumerable<IBlockingRule> BlockingRules => Enumerable.Empty<IBlockingRule>();

    public ShareDecision Decide(FamilyFacts facts)
    {
        var blocker = BlockingRules.FirstOrDefault(rule => rule.Blocks(facts));
        return blocker is null ? DecideShare(facts) : ShareDecision.Excluded(blocker.Reason);
    }

    protected abstract ShareDecision DecideShare(FamilyFacts facts);
}
