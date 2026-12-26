namespace Wirasat.Core.Heirs;

/// <summary>A condition under which one relative is excluded by another (hajb).</summary>
public interface IBlockingRule
{
    bool Blocks(FamilyFacts facts);
    string Reason { get; }
}

public sealed class BlockingRule : IBlockingRule
{
    private readonly Func<FamilyFacts, bool> _condition;

    public BlockingRule(Func<FamilyFacts, bool> condition, string reason)
    {
        _condition = condition;
        Reason = reason;
    }

    public string Reason { get; }
    public bool Blocks(FamilyFacts facts) => _condition(facts);
}
