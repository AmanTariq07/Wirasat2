namespace Wirasat.Core.Heirs;

/// <summary>Full brothers and sisters, who are excluded by a father, son or son's son.</summary>
public abstract class SiblingHeir : Heir
{
    protected SiblingHeir(int count) : base(count) { }

    public override FamilyBranch Branch => FamilyBranch.Sibling;

    protected override IEnumerable<IBlockingRule> BlockingRules => new[]
    {
        new BlockingRule(f => f.Family.Sons > 0, "Excluded because a son of the deceased is alive."),
        new BlockingRule(f => f.SonsSons > 0, "Excluded because a son's son of the deceased is alive."),
        new BlockingRule(f => f.Family.FatherAlive, "Excluded because the father of the deceased is alive.")
    };
}

public sealed class FullBrotherHeir : SiblingHeir
{
    public FullBrotherHeir(int count) : base(count) { }
    public override string Name => "Full brother";
    public override int HeadWeight => 2;

    protected override ShareDecision DecideShare(FamilyFacts facts) =>
        ShareDecision.Residuary(ResidueClass.FullBrothers,
            "Brothers take what remains. A brother receives twice a sister's portion.");
}

public sealed class FullSisterHeir : SiblingHeir
{
    public FullSisterHeir(int count) : base(count) { }
    public override string Name => "Full sister";

    protected override ShareDecision DecideShare(FamilyFacts facts)
    {
        if (facts.Family.FullBrothers > 0)
            return ShareDecision.Residuary(ResidueClass.FullBrothers,
                "Shares the remainder with a full brother, receiving half of his portion.");

        if (facts.Family.Daughters > 0 || facts.SonsDaughters > 0)
            return ShareDecision.Residuary(ResidueClass.SistersWithDaughters,
                "With daughters or son's daughters, full sisters take what remains.");

        return Count == 1
            ? ShareDecision.FixedShare(new Fraction(1, 2), "A single full sister receives 1/2.")
            : ShareDecision.FixedShare(new Fraction(2, 3), "Two or more full sisters share 2/3.");
    }
}
