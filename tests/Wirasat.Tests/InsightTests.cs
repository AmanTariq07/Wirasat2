using Wirasat.Core;
using Wirasat.Core.Persistence;

namespace Wirasat.Tests;

public class InsightTests
{
    private static CaseResult Demo(int index)
    {
        var demos = new JsonCaseRepository().LoadFolder(Path.Combine(AppContext.BaseDirectory, "data"));
        return new CaseCalculator().Calculate(demos[index]);
    }

    [Fact]
    public void Typical_family_is_the_same_under_both_rule_sets()
    {
        var result = Demo(0);
        Assert.Empty(ResultInsights.Differences(result));
        Assert.Equal(5, ResultInsights.PeopleInheriting(result, 0));
    }

    [Fact]
    public void Orphaned_granddaughter_shows_two_differences()
    {
        var result = Demo(1);
        Assert.Equal(2, ResultInsights.Differences(result).Count);
        Assert.Equal(1, ResultInsights.PeopleExcluded(result, 0));
        Assert.Equal(0, ResultInsights.PeopleExcluded(result, 1));
    }

    [Fact]
    public void Steps_start_with_assets_and_end_with_a_total_of_one()
    {
        var steps = ResultInsights.Steps(Demo(0), 0);
        Assert.Equal(2500000m, steps[0].Amount);
        Assert.Equal("All shares add up to 1.", steps[^1].Detail);
    }
}
