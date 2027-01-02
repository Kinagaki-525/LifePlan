using LifePlan.Application.Results;
using LifePlan.Application.Validators;
using LifePlan.Domain.ReferenceData;
using LifePlan.ViewModels.LifePlan;

namespace LifePlan.Tests.Application.Validators;

public class LifePlanInputValidatorTests
{
    [Theory]
    [InlineData(null)]
    [InlineData(15)]
    [InlineData(101)]
    public void Validate_RejectsMissingOrOutOfRangeAgesForBothAdults(int? age)
    {
        var input = CreateValidInput();
        input.Family.HusbandAge = age;
        input.Family.WifeAge = age;

        var errors = LifePlanInputValidator.Validate(input);

        Assert.Equal(2, errors.Count);
        Assert.Contains(errors, error => error.Key == "Family.HusbandAge");
        Assert.Contains(errors, error => error.Key == "Family.WifeAge");
    }

    [Theory]
    [InlineData(59, false)]
    [InlineData(60, true)]
    [InlineData(61, true)]
    public void Validate_WorkEndAgeMustBeAtLeastWorkStartAge(int workEndAge, bool isValid)
    {
        var input = CreateValidInput();
        input.IncomeExpense.HusbandIncome.WorkStartAge = 60;
        input.IncomeExpense.HusbandIncome.WorkEndAge = workEndAge;

        var errors = LifePlanInputValidator.Validate(input);

        AssertValidation(errors, "IncomeExpense.HusbandIncome.WorkEndAge", isValid);
    }

    [Theory]
    [InlineData(64, false)]
    [InlineData(65, false)]
    [InlineData(66, true)]
    public void Validate_PensionStartAgeMustBeAfterWorkEndAge(int pensionStartAge, bool isValid)
    {
        var input = CreateValidInput();
        input.IncomeExpense.WifeIncome.WorkEndAge = 65;
        input.IncomeExpense.WifeIncome.PensionStartAge = pensionStartAge;

        var errors = LifePlanInputValidator.Validate(input);

        AssertValidation(errors, "IncomeExpense.WifeIncome.PensionStartAge", isValid);
    }

    [Theory]
    [InlineData(29, false)]
    [InlineData(30, true)]
    [InlineData(31, true)]
    public void Validate_TravelEndAgeMustBeAtLeastStartAge(int endAge, bool isValid)
    {
        var input = CreateValidInput();
        input.LifeEvents.TravelOther.StartHusbandAge = 30;
        input.LifeEvents.TravelOther.EndHusbandAge = endAge;

        var errors = LifePlanInputValidator.Validate(input);

        AssertValidation(errors, "LifeEvents.TravelOther.EndHusbandAge", isValid);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(35, false)]
    public void Validate_CarReplacementIntervalIsIgnoredWithoutFirstPurchaseAge(int? firstPurchaseAge, bool isValid)
    {
        var input = CreateValidInput();
        input.LifeEvents.Car.FirstPurchaseHusbandAge = firstPurchaseAge;
        input.LifeEvents.Car.ReplacementIntervalYears = 0;

        var errors = LifePlanInputValidator.Validate(input);

        AssertValidation(errors, "LifeEvents.Car.ReplacementIntervalYears", isValid);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(2, false)]
    public void Validate_EducationOptionIsIgnoredOnlyWhenChildAgeIsMissing(int? childAge, bool isValid)
    {
        var input = CreateValidInput();
        input.Family.Children = [new ChildInputViewModel { Age = childAge }];
        input.LifeEvents.EducationPlans =
        [
            new ChildEducationInputViewModel { NurseryOptionValue = "invalid-test-option" }
        ];

        var errors = LifePlanInputValidator.Validate(input);

        AssertValidation(errors, "LifeEvents.EducationPlans[0].NurseryOptionValue", isValid);
    }

    private static LifePlanViewModel CreateValidInput()
    {
        return new LifePlanViewModel
        {
            CalculationSpecVersion = SimulationAssumptions.Current.CurrentCalculationSpecVersion,
            Family = new FamilyInputViewModel
            {
                HusbandAge = 30,
                WifeAge = 30
            }
        };
    }

    private static void AssertValidation(
        IReadOnlyList<LifePlanValidationError> errors,
        string expectedKey,
        bool isValid)
    {
        if (isValid)
        {
            Assert.Empty(errors);
        }
        else
        {
            Assert.Equal(expectedKey, Assert.Single(errors).Key);
        }
    }
}
