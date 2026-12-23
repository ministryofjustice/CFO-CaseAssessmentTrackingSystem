using Cfo.Cats.Application.Common.Extensions;
using NUnit.Framework;
using Shouldly;

namespace Cfo.Cats.Application.UnitTests.Common;

[TestFixture]
public class DateExtensionsTests
{
    [Test]
    public void ToUkTime_In_Summer_Adds_One_Hour()
    {
        var utc = new DateTime(2026, 7, 1, 12, 0, 0, DateTimeKind.Unspecified);

        utc.ToUkTime().ShouldBe(new DateTime(2026, 7, 1, 13, 0, 0));
    }

    [Test]
    public void ToUkTime_In_Winter_Is_Unchanged()
    {
        var utc = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

        utc.ToUkTime().ShouldBe(new DateTime(2026, 12, 1, 12, 0, 0));
    }

    [Test]
    public void ToUkTime_Treats_Local_Kind_As_Local()
    {
        var local = new DateTime(2026, 7, 1, 12, 0, 0, DateTimeKind.Utc).ToLocalTime();

        local.ToUkTime().ShouldBe(new DateTime(2026, 7, 1, 13, 0, 0));
    }

    [Test]
    public void StartOfUkDayUtc_Is_UK_Midnight_Expressed_In_Utc()
    {
        var start = DateExtensions.StartOfUkDayUtc();

        start.ToUkTime().TimeOfDay.ShouldBe(TimeSpan.Zero);
        start.ShouldBeLessThanOrEqualTo(DateTime.UtcNow);
        start.ShouldBeGreaterThan(DateTime.UtcNow.AddDays(-1).AddHours(-1));
    }

    [Test]
    public void StartOfUkDayUtc_DaysAgo_Is_Earlier_UK_Midnight()
    {
        var start = DateExtensions.StartOfUkDayUtc(30);

        start.ToUkTime().TimeOfDay.ShouldBe(TimeSpan.Zero);
        start.ToUkTime().Date.ShouldBe(DateExtensions.StartOfUkDayUtc().ToUkTime().Date.AddDays(-30));
    }
}
