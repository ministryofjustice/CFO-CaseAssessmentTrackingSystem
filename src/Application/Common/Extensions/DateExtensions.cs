namespace Cfo.Cats.Application.Common.Extensions;

public static class DateExtensions
{
    private static readonly Lazy<TimeZoneInfo> LazyUkTimeZone = new(ResolveUkTimeZone);

    private static TimeZoneInfo UkTimeZone => LazyUkTimeZone.Value;

    private static TimeZoneInfo ResolveUkTimeZone()
    {
        foreach (var id in new[] { "Europe/London", "GMT Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
            {
                // try the next identifier (IANA on Linux/macOS, Windows ID otherwise)
            }
        }

        throw new InvalidOperationException("The UK time zone (Europe/London) was not found on this host. Ensure tzdata is installed.");
    }

    /// <summary>Converts a UTC timestamp to UK time, independent of the server's time zone.</summary>
    public static DateTime ToUkTime(this DateTime utc)
    {
        var asUtc = utc.Kind == DateTimeKind.Local ? utc.ToUniversalTime() : DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(asUtc, UkTimeZone);
    }

    /// <summary>The UTC instant at which the UK calendar day, <paramref name="daysAgo"/> days before today, began.</summary>
    public static DateTime StartOfUkDayUtc(int daysAgo = 0)
    {
        var ukDate = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, UkTimeZone).Date.AddDays(-daysAgo);
        return TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(ukDate, DateTimeKind.Unspecified), UkTimeZone);
    }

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
}
