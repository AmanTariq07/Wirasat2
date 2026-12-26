namespace Wirasat.Core;

/// <summary>What remains for the heirs after costs, debts and the will.</summary>
public sealed record EstateSummary(decimal Distributable, decimal BequestPaid, string? Warning);

/// <summary>The money left behind, in rupees.</summary>
public sealed class Estate
{
    public const decimal MaxAmount = 1_000_000_000_000m;

    public decimal Assets { get; set; }
    public decimal FuneralExpenses { get; set; }
    public decimal Debts { get; set; }
    public decimal Bequest { get; set; }
    public bool HeirsApproveExcessBequest { get; set; }

    public void Validate()
    {
        Check(Assets, "Assets");
        Check(FuneralExpenses, "Funeral expenses");
        Check(Debts, "Debts");
        Check(Bequest, "Bequest");
    }

    /// <summary>Applies the order of payment: funeral, debts, will, then heirs.</summary>
    public EstateSummary Settle()
    {
        Validate();
        decimal remaining = Assets - FuneralExpenses - Debts;
        if (remaining <= 0)
            throw new InvalidEstateException("Funeral costs and debts use up the estate. There is nothing to inherit.");

        decimal bequest = Math.Min(Bequest, remaining);
        decimal limit = Math.Round(remaining / 3m, 2, MidpointRounding.ToZero);
        string? warning = null;
        if (bequest > limit && !HeirsApproveExcessBequest)
        {
            bequest = limit;
            warning = $"The will was limited to one third (Rs {limit:N2}) because the heirs have not approved more.";
        }

        decimal distributable = remaining - bequest;
        if (distributable <= 0)
            throw new InvalidEstateException("The will gives away everything. There is nothing to inherit.");
        return new EstateSummary(distributable, bequest, warning);
    }

    private static void Check(decimal value, string name)
    {
        if (value < 0 || value > MaxAmount)
            throw new InvalidEstateException($"{name} must be between 0 and {MaxAmount:N0}.");
    }
}
