namespace Wirasat.Core;

public enum Gender { Male, Female }

/// <summary>A son or daughter who died before the person whose estate is being divided.</summary>
public sealed class PredeceasedChild
{
    public Gender Gender { get; set; }
    public int Sons { get; set; }
    public int Daughters { get; set; }
}

/// <summary>The relatives who were alive when the person died.</summary>
public sealed class Family
{
    public const int MaxRelatives = 20;
    public const int MaxWives = 4;

    public Gender DeceasedGender { get; set; } = Gender.Male;
    public bool HusbandAlive { get; set; }
    public int Wives { get; set; }
    public int Sons { get; set; }
    public int Daughters { get; set; }
    public bool FatherAlive { get; set; }
    public bool MotherAlive { get; set; }
    public int FullBrothers { get; set; }
    public int FullSisters { get; set; }
    public List<PredeceasedChild> PredeceasedChildren { get; set; } = new();

    // Relatives the program does not calculate. They are asked about so that it can
    // refuse to answer when they would change the result.
    public bool HalfSiblingsAlive { get; set; }
    public bool GrandparentAlive { get; set; }
    public bool OtherPaternalRelativesAlive { get; set; }

    /// <summary>Throws if the description is impossible or outside the allowed ranges.</summary>
    public void Validate()
    {
        if (DeceasedGender == Gender.Male && HusbandAlive)
            throw new InvalidFamilyException("A deceased man cannot leave a husband.");
        if (DeceasedGender == Gender.Female && Wives > 0)
            throw new InvalidFamilyException("A deceased woman cannot leave a wife.");

        CheckRange(Wives, MaxWives, "wives");
        CheckRange(Sons, MaxRelatives, "sons");
        CheckRange(Daughters, MaxRelatives, "daughters");
        CheckRange(FullBrothers, MaxRelatives, "full brothers");
        CheckRange(FullSisters, MaxRelatives, "full sisters");

        if (PredeceasedChildren is null)
            throw new InvalidFamilyException("The list of predeceased children is missing.");
        if (PredeceasedChildren.Count > MaxRelatives)
            throw new InvalidFamilyException($"At most {MaxRelatives} predeceased children are supported.");
        foreach (var child in PredeceasedChildren)
        {
            if (child is null)
                throw new InvalidFamilyException("A predeceased child entry is empty.");
            CheckRange(child.Sons, MaxRelatives, "grandsons in one line");
            CheckRange(child.Daughters, MaxRelatives, "granddaughters in one line");
        }
    }

    private static void CheckRange(int value, int max, string what)
    {
        if (value < 0 || value > max)
            throw new InvalidFamilyException($"The number of {what} must be between 0 and {max}.");
    }
}
