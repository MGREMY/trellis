using System.Globalization;

namespace MGremy.Platform.Scheduling.Quartz;

/// <summary>Converts the 5-field UTC cron of the platform into the 6-field expression of Quartz.</summary>
internal static class CronConverter
{
    private static readonly string[] _months = ["JAN", "FEB", "MAR", "APR", "MAY", "JUN", "JUL", "AUG", "SEP", "OCT", "NOV", "DEC"];
    private static readonly string[] _days = ["SUN", "MON", "TUE", "WED", "THU", "FRI", "SAT"];

    public static bool TryConvert(string cron, out string quartz, out string error)
    {
        quartz = string.Empty;
        var fields = (cron ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (fields.Length != 5)
        {
            error = "it must have 5 fields: minute hour day-of-month month day-of-week";
            return false;
        }

        if (!TryParse(fields[0], "minute", 0, 59, null, false, out var minutes, out error)
            || !TryParse(fields[1], "hour", 0, 23, null, false, out var hours, out error)
            || !TryParse(fields[2], "day-of-month", 1, 31, null, false, out var daysOfMonth, out error)
            || !TryParse(fields[3], "month", 1, 12, _months, false, out var months, out error)
            || !TryParse(fields[4], "day-of-week", 0, 7, _days, true, out var daysOfWeek, out error))
            return false;

        var anyDayOfMonth = daysOfMonth.Count == 31;
        var anyDayOfWeek = daysOfWeek.Count == 7;
        if (!anyDayOfMonth && !anyDayOfWeek)
        {
            error = "a day-of-month and a day-of-week cannot both be restricted: cron means 'either', which Quartz cannot express";
            return false;
        }

        var dayOfMonth = anyDayOfMonth ? anyDayOfWeek ? "*" : "?" : Join(daysOfMonth);
        // Cron counts the days from Sunday = 0 (or 7), Quartz from Sunday = 1
        var dayOfWeek = anyDayOfWeek ? "?" : Join(daysOfWeek.Select(x => x + 1).ToList());

        quartz = $"0 {Join(minutes, 60)} {Join(hours, 24)} {dayOfMonth} {Join(months, 12)} {dayOfWeek}";
        error = string.Empty;

        return true;
    }

    private static string Join(IReadOnlyCollection<int> values, int all = -1)
    {
        return values.Count == all ? "*" : string.Join(',', values);
    }

    // Every field is expanded into its values: the meaning of a step or a range is then the one of cron, not of Quartz
    private static bool TryParse(
        string field,
        string name,
        int min,
        int max,
        string[]? names,
        bool isDayOfWeek,
        out List<int> values,
        out string error)
    {
        var set = new SortedSet<int>();
        values = [];
        error = string.Empty;

        foreach (var part in field.Split(','))
        {
            var stepParts = part.Split('/');
            if (stepParts.Length > 2)
                return Fail($"the {name} '{part}' is not valid", out error);

            var step = 1;
            if (stepParts.Length == 2
                && (!int.TryParse(stepParts[1], NumberStyles.None, CultureInfo.InvariantCulture, out step) || step < 1))
                return Fail($"the step of the {name} '{part}' must be a positive number", out error);

            var range = stepParts[0];
            int start;
            int end;
            if (range == "*")
            {
                (start, end) = (min, max);
            }
            else
            {
                var bounds = range.Split('-');
                if (bounds.Length > 2 || !TryValue(bounds[0], out start))
                    return Fail($"the {name} '{part}' is not valid", out error);

                end = start;
                if (bounds.Length == 2 && !TryValue(bounds[1], out end))
                    return Fail($"the {name} '{part}' is not valid", out error);
                if (bounds.Length == 1 && stepParts.Length == 2)
                    end = max;

                if (start < min || start > max || end < min || end > max)
                    return Fail($"the {name} '{part}' is out of range {min}-{max}", out error);
            }

            if (isDayOfWeek)
            {
                // 7 is Sunday too, and a range may wrap through Sunday (FRI-MON)
                if (end < start)
                    end += 7;
                for (var day = start; day <= end; day += step)
                    set.Add(day % 7);
            }
            else
            {
                if (end < start)
                    return Fail($"the range of the {name} '{part}' goes backwards", out error);
                for (var value = start; value <= end; value += step)
                    set.Add(value);
            }
        }

        values = [.. set];

        return true;

        bool TryValue(string text, out int value)
        {
            if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value))
                return true;

            value = Name(text);

            return value >= 0;
        }

        int Name(string text)
        {
            var index = names is null ? -1 : Array.IndexOf(names, text.ToUpperInvariant());

            return index < 0 ? -1 : index + (isDayOfWeek ? 0 : min);
        }
    }

    private static bool Fail(string message, out string error)
    {
        error = message;

        return false;
    }
}
