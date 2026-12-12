using System;

namespace LuluPet.Core.Companion;

public sealed class CompanionTimeTracker
{
    private double _fractionalSeconds;

    public CompanionTimeTracker(DateOnly localDate, long totalSeconds)
    {
        LocalDate = localDate;
        TotalSeconds = Math.Max(0, totalSeconds);
    }

    public DateOnly LocalDate { get; private set; }

    public long TotalSeconds { get; private set; }

    public long Tick(TimeSpan elapsed, DateOnly currentLocalDate)
    {
        if (currentLocalDate != LocalDate)
        {
            LocalDate = currentLocalDate;
            TotalSeconds = 0;
            _fractionalSeconds = 0;
        }

        if (elapsed <= TimeSpan.Zero)
        {
            return 0;
        }

        _fractionalSeconds += elapsed.TotalSeconds;
        var wholeSeconds = (long)Math.Floor(_fractionalSeconds);
        if (wholeSeconds <= 0)
        {
            return 0;
        }

        _fractionalSeconds -= wholeSeconds;
        TotalSeconds += wholeSeconds;
        return wholeSeconds;
    }

    public static IEnumerable<(DateOnly Date, TimeSpan Elapsed)> SplitDays(
        DateTimeOffset start, DateTimeOffset end, TimeZoneInfo zone)
    {
        while (start < end)
        {
            var localStart = TimeZoneInfo.ConvertTime(start, zone);
            var day = DateOnly.FromDateTime(localStart.Date);
            if (day == DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(end, zone).Date))
            {
                yield return (day, end - start);
                yield break;
            }

            var midnight = localStart.Date.AddDays(1);
            // A few time zones advance the clock at midnight.
            while (zone.IsInvalidTime(midnight)) midnight = midnight.AddMinutes(1);
            var boundary = new DateTimeOffset(midnight, zone.GetUtcOffset(midnight));
            if (boundary > end || boundary <= start) boundary = end;
            yield return (day, boundary - start);
            start = boundary;
        }
    }

    public void Reset(DateOnly localDate, long totalSeconds)
    {
        LocalDate = localDate;
        TotalSeconds = Math.Max(0, totalSeconds);
        _fractionalSeconds = 0;
    }

    public string FormatTrayText()
    {
        return FormatTrayText(TotalSeconds);
    }

    public static string FormatTrayText(long totalSeconds)
    {
        var normalizedSeconds = Math.Max(0, totalSeconds);
        var hours = normalizedSeconds / 3600;
        var minutes = normalizedSeconds % 3600 / 60;
        return $"噜噜今天已经陪伴：{hours}h {minutes}min";
    }
}
