namespace Wirasat.Core.Heirs;

/// <summary>Creates one <see cref="Heir"/> object for each kind of relative that exists.</summary>
public static class HeirFactory
{
    public static IReadOnlyList<Heir> Create(FamilyFacts facts)
    {
        var f = facts.Family;
        var heirs = new List<Heir>();

        if (f.HusbandAlive) heirs.Add(new HusbandHeir());
        if (f.Wives > 0) heirs.Add(new WifeHeir(f.Wives));
        if (f.FatherAlive) heirs.Add(new FatherHeir());
        if (f.MotherAlive) heirs.Add(new MotherHeir());
        if (f.Sons > 0) heirs.Add(new SonHeir(f.Sons));
        if (f.Daughters > 0) heirs.Add(new DaughterHeir(f.Daughters));
        if (facts.SonsSons > 0) heirs.Add(new SonsSonHeir(facts.SonsSons));
        if (facts.SonsDaughters > 0) heirs.Add(new SonsDaughterHeir(facts.SonsDaughters));
        if (f.FullBrothers > 0) heirs.Add(new FullBrotherHeir(f.FullBrothers));
        if (f.FullSisters > 0) heirs.Add(new FullSisterHeir(f.FullSisters));

        return heirs;
    }
}
