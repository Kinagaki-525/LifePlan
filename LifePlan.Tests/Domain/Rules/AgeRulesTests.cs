using LifePlan.Domain.Rules;

namespace LifePlan.Tests.Domain.Rules;

public class AgeRulesTests
{
    [Theory]
    [InlineData(15, false)]
    [InlineData(16, true)]
    [InlineData(60, true)]
    [InlineData(100, true)]
    [InlineData(101, false)]
    public void IsAdultAgeInRange_RespectsInclusiveBoundaries(int age, bool expected)
    {
        Assert.Equal(expected, AgeRules.IsAdultAgeInRange(age));
    }

    [Theory]
    [InlineData(-21, false)]
    [InlineData(-20, true)]
    [InlineData(-1, true)]
    [InlineData(0, true)]
    [InlineData(30, true)]
    [InlineData(31, false)]
    public void IsChildAgeInRange_AllowsFutureBirthAndInclusiveBoundaries(int age, bool expected)
    {
        Assert.Equal(expected, AgeRules.IsChildAgeInRange(age));
    }
}
