using System.Globalization;

namespace Souqly.Business.Services.Hubs;

public static class HubWorkingCalendar
{
    public static bool IsWorkingDay(DateOnly date, string workingDays, string closedDays, IReadOnlySet<DateOnly>? holidays = null)
    {
        if (holidays?.Contains(date) == true) return false;
        var day = date.ToString("dddd", CultureInfo.InvariantCulture);
        var closed = SplitDays(closedDays);
        var working = SplitDays(workingDays);
        return working.Contains(day) && !closed.Contains(day);
    }

    public static DateOnly AddWorkingDays(DateOnly start, int workingDays, string workingDaysCsv, string closedDaysCsv, IReadOnlySet<DateOnly>? holidays = null)
    {
        if (workingDays < 0) throw new ArgumentOutOfRangeException(nameof(workingDays));
        if (workingDays == 0) return start;
        var availableDays = SplitDays(workingDaysCsv).Except(SplitDays(closedDaysCsv), StringComparer.OrdinalIgnoreCase);
        if (!availableDays.Any()) throw new InvalidOperationException("The hub has no available working days.");

        var result = start;
        var remaining = workingDays;
        var searchedDays = 0;
        while (remaining > 0)
        {
            if (++searchedDays > 3660) throw new InvalidOperationException("Could not find enough working days in the configured calendar.");
            result = result.AddDays(1);
            if (IsWorkingDay(result, workingDaysCsv, closedDaysCsv, holidays)) remaining--;
        }
        return result;
    }

    private static HashSet<string> SplitDays(string value) => value
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .ToHashSet(StringComparer.OrdinalIgnoreCase);
}
