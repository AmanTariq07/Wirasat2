namespace Wirasat.Core.Heirs;

/// <summary>A read-only view of a family that answers the questions the share rules ask.</summary>
public sealed class FamilyFacts
{
    public FamilyFacts(Family family)
    {
        Family = family;
        var sonLines = family.PredeceasedChildren.Where(c => c.Gender == Gender.Male).ToList();
        SonsSons = sonLines.Sum(c => c.Sons);
        SonsDaughters = sonLines.Sum(c => c.Daughters);
    }

    public Family Family { get; }
    public int SonsSons { get; }
    public int SonsDaughters { get; }

    public bool HasSpouse => Family.HusbandAlive || Family.Wives > 0;
    public bool HasMaleDescendant => Family.Sons > 0 || SonsSons > 0;
    public bool HasDescendant => HasMaleDescendant || Family.Daughters > 0 || SonsDaughters > 0;
    public int SiblingCount => Family.FullBrothers + Family.FullSisters;

    /// <summary>The spouse's Qur'anic share (zero when there is no spouse).</summary>
    public Fraction SpouseShare
    {
        get
        {
            if (Family.HusbandAlive) return new Fraction(1, HasDescendant ? 4 : 2);
            if (Family.Wives > 0) return new Fraction(1, HasDescendant ? 8 : 4);
            return Fraction.Zero;
        }
    }
}
