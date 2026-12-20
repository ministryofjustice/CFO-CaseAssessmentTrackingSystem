using Cfo.Cats.Application.Common.Extensions;
using NUnit.Framework;
using Shouldly;

namespace Cfo.Cats.Application.UnitTests.Common;

public class DateOfBirthForAgeTests
{
    private static readonly DateOnly[] AsOfDates =
    [
        new(2024, 2, 28),
        new(2024, 2, 29),
        new(2024, 3, 1),
        new(2025, 2, 28),
        new(2025, 3, 1),
        new(2025, 12, 31),
        new(2026, 1, 1),
    ];

    [TestCaseSource(nameof(AsOfDates))]
    public void DateOfBirthBounds_ShouldMatchCalculateAge(DateOnly asOf)
    {
        foreach (var age in new[] { 0, 1, 18, 21, 65 })
        {
            var latest = asOf.LatestDateOfBirthForMinimumAge(age);
            var earliest = asOf.EarliestDateOfBirthForMaximumAge(age);

            // Every date of birth within a few years of the boundaries, including 29 February.
            for (var dob = asOf.AddYears(-(age + 2)); dob <= asOf.AddYears(-Math.Max(age - 1, 0)); dob = dob.AddDays(1))
            {
                var actualAge = dob.CalculateAge(asOf);

                (dob <= latest).ShouldBe(actualAge >= age, $"min age {age}, dob {dob}, as of {asOf}");
                (dob >= earliest).ShouldBe(actualAge <= age, $"max age {age}, dob {dob}, as of {asOf}");
            }
        }
    }
}
