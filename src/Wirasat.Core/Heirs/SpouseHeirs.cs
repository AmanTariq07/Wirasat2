namespace Wirasat.Core.Heirs;

/// <summary>A husband or wife. Spouses do not receive any returned surplus (radd).</summary>
public abstract class SpouseHeir : Heir
{
    protected SpouseHeir(int count) : base(count) { }

    public override FamilyBranch Branch => FamilyBranch.Spouse;

    protected override ShareDecision DecideShare(FamilyFacts facts)
    {
        string because = facts.HasDescendant
            ? "because the deceased left a child or son's child"
            : "because the deceased left no child or son's child";
        return ShareDecision.FixedShare(facts.SpouseShare, $"{Name}: {facts.SpouseShare} {because}.");
    }
}

public sealed class HusbandHeir : SpouseHeir
{
    public HusbandHeir() : base(1) { }
    public override string Name => "Husband";
}

public sealed class WifeHeir : SpouseHeir
{
    public WifeHeir(int count) : base(count) { }
    public override string Name => "Wife";
}
