using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ReShout;

internal static class MilitaryTime
{
    public static bool TryParseList(string input, out List<int> minutes, out string error)
    {
        minutes = [];
        error = string.Empty;

        var values = input.Split([',', ';', ' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        if (values.Length == 0)
        {
            error = "Enter at least one local time, such as 1800 or 18:00.";
            return false;
        }

        foreach (var value in values)
        {
            if (!TryParse(value, out var minute))
            {
                error = $"'{value}' is not a valid military time.";
                minutes = [];
                return false;
            }

            minutes.Add(minute);
        }

        minutes = minutes.Distinct().Order().ToList();
        return true;
    }

    public static string FormatList(IEnumerable<int> minutes)
    {
        return string.Join(", ", minutes.Order().Select(Format));
    }

    public static string Format(int minuteOfDay)
    {
        var normalized = Math.Clamp(minuteOfDay, 0, 1439);
        return $"{normalized / 60:00}{normalized % 60:00}";
    }

    private static bool TryParse(string input, out int minuteOfDay)
    {
        minuteOfDay = 0;
        var normalized = input.Trim().Replace(":", string.Empty, StringComparison.Ordinal);
        if (normalized.Length is < 3 or > 4 ||
            !int.TryParse(normalized, NumberStyles.None, CultureInfo.InvariantCulture, out var value))
        {
            return false;
        }

        var hour = value / 100;
        var minute = value % 100;
        if (hour is < 0 or > 23 || minute is < 0 or > 59)
        {
            return false;
        }

        minuteOfDay = (hour * 60) + minute;
        return true;
    }
}
