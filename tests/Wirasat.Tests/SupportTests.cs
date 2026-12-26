using Wirasat.Core;
using Wirasat.Core.Persistence;
using Wirasat.Core.Reports;

namespace Wirasat.Tests;

public class FractionTests
{
    [Fact]
    public void Arithmetic_stays_exact_and_reduced()
    {
        Assert.Equal("1/2", (new Fraction(1, 3) + new Fraction(1, 6)).ToString());
        Assert.Equal(new Fraction(1, 2), new Fraction(2, 4));
        Assert.Equal(Fraction.Zero, default(Fraction));
    }

    [Fact]
    public void Zero_denominator_is_rejected() =>
        Assert.Throws<DivideByZeroException>(() => new Fraction(1, 0));
}

public class EstateTests
{
    [Fact]
    public void Will_is_limited_to_one_third_without_approval()
    {
        var summary = new Estate { Assets = 900000, Bequest = 600000 }.Settle();
        Assert.Equal(300000m, summary.BequestPaid);
        Assert.Equal(600000m, summary.Distributable);
        Assert.NotNull(summary.Warning);
    }

    [Fact]
    public void Debts_larger_than_assets_are_rejected() =>
        Assert.Throws<InvalidEstateException>(() => new Estate { Assets = 10, Debts = 20 }.Settle());

    [Fact]
    public void Negative_money_is_rejected() =>
        Assert.Throws<InvalidEstateException>(() => new Estate { Assets = -1 }.Settle());
}

public class FileTests
{
    private static string TempFile() => Path.Combine(Path.GetTempPath(), $"wirasat-{Guid.NewGuid():N}.json");

    private static IReadOnlyList<InheritanceCase> Demos() =>
        new JsonCaseRepository().LoadFolder(Path.Combine(AppContext.BaseDirectory, "data"));

    [Fact]
    public void Every_demo_case_loads_and_calculates()
    {
        var demos = Demos();
        Assert.Equal(6, demos.Count);
        foreach (var demo in demos)
        {
            var result = new CaseCalculator().Calculate(demo);
            Assert.All(result.Outcomes, o => Assert.Null(o.Error));
        }
    }

    [Fact]
    public void Saved_case_can_be_loaded_again()
    {
        var repository = new JsonCaseRepository();
        string path = TempFile();
        try
        {
            repository.Save(Demos()[1], path);
            var loaded = repository.Load(path);
            Assert.Equal(1, loaded.Family.Sons);
            Assert.Single(loaded.Family.PredeceasedChildren);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Damaged_file_gives_a_clear_error()
    {
        string path = TempFile();
        File.WriteAllText(path, "{ not json");
        try
        {
            Assert.Throws<CaseFileException>(() => new JsonCaseRepository().Load(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Reports_contain_the_rupee_amounts()
    {
        var result = new CaseCalculator().Calculate(Demos()[0]);
        Assert.Contains("300,000.00", new HtmlReportWriter().Build(result));
        Assert.Contains("300000.00", new CsvReportWriter().Build(result));
    }
}
