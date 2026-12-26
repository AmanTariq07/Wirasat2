namespace Wirasat.Core.Heirs;

public sealed class FatherHeir : Heir
{
    public FatherHeir() : base(1) { }
    public override string Name => "Father";
    public override FamilyBranch Branch => FamilyBranch.Parent;

    protected override ShareDecision DecideShare(FamilyFacts facts)
    {
        if (facts.HasMaleDescendant)
            return ShareDecision.FixedShare(new Fraction(1, 6),
                "Receives 1/6 because there is a son or son's son.");

        if (facts.HasDescendant)
            return new ShareDecision(new Fraction(1, 6), ResidueClass.Father,
                "Receives 1/6, plus anything left, because there are only female descendants.");

        return ShareDecision.Residuary(ResidueClass.Father,
            "With no descendant, the father takes what remains after the fixed shares.");
    }
}

public sealed class MotherHeir : Heir
{
    public MotherHeir() : base(1) { }
    public override string Name => "Mother";
    public override FamilyBranch Branch => FamilyBranch.Parent;

    protected override ShareDecision DecideShare(FamilyFacts facts)
    {
        if (facts.HasDescendant || facts.SiblingCount >= 2)
            return ShareDecision.FixedShare(new Fraction(1, 6),
                "Receives 1/6 because there is a descendant, or two or more brothers and sisters.");

        // The two cases known as al-Umariyyatan.
        if (facts.HasSpouse && facts.Family.FatherAlive)
        {
            var share = (Fraction.One - facts.SpouseShare) * new Fraction(1, 3);
            return ShareDecision.FixedShare(share,
                $"With a spouse and the father, the mother receives 1/3 of what is left after the spouse ({share}).");
        }

        return ShareDecision.FixedShare(new Fraction(1, 3),
            "Receives 1/3 because there is no descendant and fewer than two siblings.");
    }
}
