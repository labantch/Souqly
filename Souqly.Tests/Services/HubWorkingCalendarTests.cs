using Xunit;
using Souqly.Business.Services.Hubs;

namespace Souqly.Tests;

public class HubWorkingCalendarTests
{
    private const string WorkingDays = "Saturday,Sunday,Monday,Tuesday,Wednesday,Thursday";
    private const string ClosedDays = "Friday";

    [Fact]
    public void Friday_is_closed_by_default() =>
        Assert.False(HubWorkingCalendar.IsWorkingDay(new DateOnly(2026, 12, 18), WorkingDays, ClosedDays));

    [Fact]
    public void Thursday_is_a_working_day() =>
        Assert.True(HubWorkingCalendar.IsWorkingDay(new DateOnly(2026, 12, 17), WorkingDays, ClosedDays));

    [Fact]
    public void Adds_working_days_and_skips_friday() =>
        Assert.Equal(new DateOnly(2026, 12, 19), HubWorkingCalendar.AddWorkingDays(new DateOnly(2026, 12, 17), 1, WorkingDays, ClosedDays));

    [Fact]
    public void Skips_registered_holidays()
    {
        var holiday = new DateOnly(2026, 12, 19);
        var result = HubWorkingCalendar.AddWorkingDays(new DateOnly(2026, 12, 17), 1, WorkingDays, ClosedDays, new HashSet<DateOnly> { holiday });
        Assert.Equal(new DateOnly(2026, 12, 20), result);
    }
}
