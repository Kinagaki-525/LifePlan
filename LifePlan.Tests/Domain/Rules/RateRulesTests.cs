using LifePlan.Domain.Rules;

namespace LifePlan.Tests.Domain.Rules;

public class RateRulesTests
{
    public static TheoryData<decimal, bool> ExpectedAnnualReturnRateCases => new()
    {
        { -0.01m, false },
        { 0m, true },
        { 0.01m, true },
        { 19.99m, true },
        { 20m, true },
        { 20.01m, false }
    };

    [Theory]
    [MemberData(nameof(ExpectedAnnualReturnRateCases))]
    public void IsExpectedAnnualReturnRateInRange_RespectsInclusiveBoundaries(decimal rate, bool expected)
    {
        Assert.Equal(expected, RateRules.IsExpectedAnnualReturnRateInRange(rate));
    }
}
