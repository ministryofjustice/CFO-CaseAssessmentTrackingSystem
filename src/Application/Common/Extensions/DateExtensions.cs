namespace Cfo.Cats.Application.Common.Extensions;

public static class DateExtensions
{
    public static int CalculateAge(this DateOnly date)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        return date.CalculateAge(today);
    }

    public static int CalculateAge(this DateOnly date, DateTime asOf) => date.CalculateAge(DateOnly.FromDateTime(asOf));

    public static int CalculateAge(this DateOnly date, DateOnly asOf)
    {
        var age = asOf.Year - date.Year;

        // Adjust if the birthday hasn't occurred yet this year
        if (date > asOf.AddYears(-age))
        {
            age--;
        }

        return age;
    }

    /// <summary>
    /// The latest date of birth for someone to be at least <paramref name="age"/> on <paramref name="asOf"/>.
    /// </summary>
    public static DateOnly LatestDateOfBirthForMinimumAge(this DateOnly asOf, int age) => asOf.AddYears(-age);

    /// <summary>
    /// The earliest date of birth for someone to be at most <paramref name="age"/> on <paramref name="asOf"/>.
    /// </summary>
    public static DateOnly EarliestDateOfBirthForMaximumAge(this DateOnly asOf, int age) => asOf.AddYears(-(age + 1)).AddDays(1);
}
