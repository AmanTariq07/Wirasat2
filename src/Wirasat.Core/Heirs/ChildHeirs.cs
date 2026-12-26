namespace Wirasat.Core.Heirs;

public sealed class SonHeir : Heir
{
    public SonHeir(int count) : base(count) { }
    public override string Name => "Son";
    public override FamilyBranch Branch => FamilyBranch.Child;
    public override int HeadWeight => 2;

    protected override ShareDecision DecideShare(FamilyFacts facts) =>
        ShareDecision.Residuary(ResidueClass.Sons,
            "Sons take what remains after the fixed shares. A son receives twice a daughter's portion.");
}

public sealed class DaughterHeir : Heir
{
    public DaughterHeir(int count) : base(count) { }
    public override string Name => "Daughter";
    public override FamilyBranch Branch => FamilyBranch.Child;

    protected override ShareDecision DecideShare(FamilyFacts facts)
    {
        if (facts.Family.Sons > 0)
            return ShareDecision.Residuary(ResidueClass.Sons,
                "With a son, daughters share the remainder with him. Each receives half of a son's portion.");

        return Count == 1
            ? ShareDecision.FixedShare(new Fraction(1, 2), "A single daughter with no son receives 1/2.")
            : ShareDecision.FixedShare(new Fraction(2, 3), "Two or more daughters with no son share 2/3.");
    }
}

public sealed class SonsSonHeir : Heir
{
    public SonsSonHeir(int count) : base(count) { }
    public override string Name => "Son's son";
    public override FamilyBranch Branch => FamilyBranch.Grandchild;
    public override int HeadWeight => 2;

    protected override IEnumerable<IBlockingRule> BlockingRules => new[]
    {
        new BlockingRule(f => f.Family.Sons > 0, "Excluded because a son of the deceased is alive.")
    };

    protected override ShareDecision DecideShare(FamilyFacts facts) =>
        ShareDecision.Residuary(ResidueClass.SonsSons, "With no son alive, a son's son takes the remainder.");
}

public sealed class SonsDaughterHeir : Heir
{
    public SonsDaughterHeir(int count) : base(count) { }
    public override string Name => "Son's daughter";
    public override FamilyBranch Branch => FamilyBranch.Grandchild;

    protected override IEnumerable<IBlockingRule> BlockingRules => new[]
    {
        new BlockingRule(f => f.Family.Sons > 0, "Excluded because a son of the deceased is alive."),
        new BlockingRule(f => f.Family.Daughters >= 2 && f.SonsSons == 0,
            "Excluded because two or more daughters have used the whole 2/3 and there is no son's son.")
    };

    protected override ShareDecision DecideShare(FamilyFacts facts)
    {
        if (facts.SonsSons > 0)
            return ShareDecision.Residuary(ResidueClass.SonsSons,
                "Shares the remainder with a son's son, receiving half of his portion.");

        if (facts.Family.Daughters == 1)
            return ShareDecision.FixedShare(new Fraction(1, 6),
                "Receives 1/6, which completes the daughters' 2/3 alongside one daughter.");

        return Count == 1
            ? ShareDecision.FixedShare(new Fraction(1, 2), "A single son's daughter with no daughter receives 1/2.")
            : ShareDecision.FixedShare(new Fraction(2, 3), "Two or more son's daughters with no daughter share 2/3.");
    }
}
