using Wirasat.Core;
using Wirasat.Core.Rules;

namespace Wirasat.Tests;

/// <summary>Each expected value below was worked out by hand.</summary>
public class RulesTests
{
    private static readonly HanafiRules Hanafi = new();
    private static readonly PakistanLawRules Pakistan = new();

    private static void AssertTotal(Distribution d, string relation, long n, long den) =>
        Assert.Equal(new Fraction(n, den), d.Allocations.Single(a => a.Relation == relation).TotalShare);

    [Fact]
    public void Typical_family()
    {
        var d = Hanafi.Distribute(new Family { Wives = 1, MotherAlive = true, Sons = 1, Daughters = 2 });
        AssertTotal(d, "Wife", 1, 8);
        AssertTotal(d, "Mother", 1, 6);
        AssertTotal(d, "Son", 17, 48);
        AssertTotal(d, "Daughter", 17, 48);
    }

    [Fact]
    public void Orphaned_granddaughter_differs_between_rule_sets()
    {
        var family = new Family
        {
            Sons = 1,
            PredeceasedChildren = { new PredeceasedChild { Gender = Gender.Male, Daughters = 1 } }
        };

        var classical = Hanafi.Distribute(family);
        AssertTotal(classical, "Son", 1, 1);
        AssertTotal(classical, "Son's daughter (line 1)", 0, 1);

        var statute = Pakistan.Distribute(family);
        AssertTotal(statute, "Son", 1, 2);
        AssertTotal(statute, "Son's daughter (line 1)", 1, 2);
    }

    [Fact]
    public void Awl_reduces_all_fixed_shares()
    {
        var d = Hanafi.Distribute(new Family
        {
            DeceasedGender = Gender.Female, HusbandAlive = true, FullSisters = 2
        });
        AssertTotal(d, "Husband", 3, 7);
        AssertTotal(d, "Full sister", 4, 7);
        Assert.Contains(d.Notes, n => n.StartsWith("'Awl"));
    }

    [Fact]
    public void Radd_returns_surplus_but_not_to_the_wife()
    {
        var d = Hanafi.Distribute(new Family { Wives = 1, MotherAlive = true, Daughters = 1 });
        AssertTotal(d, "Wife", 1, 8);
        AssertTotal(d, "Mother", 7, 32);
        AssertTotal(d, "Daughter", 21, 32);
    }

    [Fact]
    public void Mother_takes_a_third_of_the_remainder_after_a_husband()
    {
        var d = Hanafi.Distribute(new Family
        {
            DeceasedGender = Gender.Female, HusbandAlive = true, FatherAlive = true, MotherAlive = true
        });
        AssertTotal(d, "Husband", 1, 2);
        AssertTotal(d, "Mother", 1, 6);
        AssertTotal(d, "Father", 1, 3);
    }

    [Fact]
    public void Sister_takes_the_remainder_beside_a_daughter()
    {
        var d = Hanafi.Distribute(new Family { Daughters = 1, FullSisters = 1 });
        AssertTotal(d, "Daughter", 1, 2);
        AssertTotal(d, "Full sister", 1, 2);
    }

    [Fact]
    public void Father_blocks_brothers_but_they_still_reduce_the_mother()
    {
        var d = Hanafi.Distribute(new Family { FatherAlive = true, MotherAlive = true, FullBrothers = 2 });
        AssertTotal(d, "Mother", 1, 6);
        AssertTotal(d, "Father", 5, 6);
        AssertTotal(d, "Full brother", 0, 1);
    }

    [Fact]
    public void Sons_daughter_completes_two_thirds_beside_one_daughter()
    {
        var d = Hanafi.Distribute(new Family
        {
            Daughters = 1,
            FullBrothers = 1,
            PredeceasedChildren = { new PredeceasedChild { Gender = Gender.Male, Daughters = 1 } }
        });
        AssertTotal(d, "Daughter", 1, 2);
        AssertTotal(d, "Son's daughter (line 1)", 1, 6);
        AssertTotal(d, "Full brother", 1, 3);
    }

    [Fact]
    public void Section_4_covers_the_children_of_a_predeceased_daughter()
    {
        var d = Pakistan.Distribute(new Family
        {
            Sons = 1,
            PredeceasedChildren = { new PredeceasedChild { Gender = Gender.Female, Sons = 1, Daughters = 1 } }
        });
        AssertTotal(d, "Son", 2, 3);
        AssertTotal(d, "Daughter's son (line 1)", 2, 9);
        AssertTotal(d, "Daughter's daughter (line 1)", 1, 9);
    }

    [Theory]
    [InlineData(true, false, false)]   // grandparent with a dead parent
    [InlineData(false, true, false)]   // half-siblings who may inherit
    [InlineData(false, false, true)]   // surplus belonging to a cousin
    public void Refuses_cases_it_cannot_answer(bool grandparent, bool halfSiblings, bool cousins)
    {
        var family = new Family
        {
            Daughters = 1,
            GrandparentAlive = grandparent,
            HalfSiblingsAlive = halfSiblings,
            OtherPaternalRelativesAlive = cousins
        };
        Assert.Throws<UnsupportedCaseException>(() => Hanafi.Distribute(family));
    }

    [Fact]
    public void Refuses_a_wife_as_the_only_heir() =>
        Assert.Throws<UnsupportedCaseException>(() => Hanafi.Distribute(new Family { Wives = 1 }));

    [Fact]
    public void Rejects_an_impossible_family() =>
        Assert.Throws<InvalidFamilyException>(() =>
            Hanafi.Distribute(new Family { DeceasedGender = Gender.Male, HusbandAlive = true }));

    [Fact]
    public void Shares_always_add_up_to_exactly_one()
    {
        var random = new Random(2026);
        int answered = 0;

        for (int i = 0; i < 5000; i++)
        {
            bool male = random.Next(2) == 0;
            var family = new Family
            {
                DeceasedGender = male ? Gender.Male : Gender.Female,
                Wives = male ? random.Next(3) : 0,
                HusbandAlive = !male && random.Next(2) == 0,
                Sons = random.Next(3),
                Daughters = random.Next(4),
                FatherAlive = random.Next(2) == 0,
                MotherAlive = random.Next(2) == 0,
                FullBrothers = random.Next(3),
                FullSisters = random.Next(3)
            };
            if (random.Next(2) == 0)
                family.PredeceasedChildren.Add(new PredeceasedChild
                {
                    Gender = random.Next(2) == 0 ? Gender.Male : Gender.Female,
                    Sons = random.Next(3),
                    Daughters = random.Next(3)
                });

            foreach (IInheritanceRules rules in new IInheritanceRules[] { Hanafi, Pakistan })
            {
                try
                {
                    var d = rules.Distribute(family);
                    var total = d.Allocations.Aggregate(Fraction.Zero, (sum, a) => sum + a.TotalShare);
                    Assert.Equal(Fraction.One, total);
                    answered++;
                }
                catch (UnsupportedCaseException)
                {
                    // Refusing is allowed; returning shares that do not add up is not.
                }
            }
        }

        Assert.True(answered > 5000);
    }
}
