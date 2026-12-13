using System.Globalization;

namespace CubeCdrReader;

/// <summary>Sorting and filter-box parsing shared by every user interface.</summary>
public static class RecordView
{
    public const string TimeHint = "2026-11-17 09:00:00";

    /// <summary>Text columns that get their own filter box, in display order.</summary>
    public static readonly IReadOnlyList<Column> TextFilterColumns =
        [Column.Calling, Column.Called, Column.Codec, Column.Cause, Column.Release, Column.RemoteIp, Column.CallId];

    /// <summary>Choices for the Forwarded filter. The first means "don't filter".</summary>
    public static readonly IReadOnlyList<string> ForwardedChoices = ["Any", "Yes", "No", "Forwarding event", "Unknown"];

    private static readonly string[] TimeFormats =
    [
        "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH:mm", "yyyy-MM-dd'T'HH:mm:ss", "yyyy-MM-dd'T'HH:mm", "yyyy-MM-dd"
    ];

    /// <summary>Sorts rows by a column: times and durations by value, everything else as text.</summary>
    public static List<string[]> Sort(IEnumerable<string[]> rows, Column column, bool descending)
    {
        string Cell(string[] row) => row[(int)column];
        IEnumerable<string[]> By<TKey>(Func<string[], TKey> key, IComparer<TKey>? comparer = null) =>
            descending ? rows.OrderByDescending(key, comparer) : rows.OrderBy(key, comparer);

        return (column switch
        {
            Column.Setup or Column.Connect or Column.End => By(row => Cdr.Timestamp(Cell(row))?.Clock),
            Column.Duration => By<double?>(row => double.TryParse(Cell(row), NumberStyles.Float,
                CultureInfo.InvariantCulture, out double seconds) ? seconds : null),
            _ => By(Cell, StringComparer.OrdinalIgnoreCase)
        }).ToList();
    }

    /// <summary>
    /// Turns what was typed in the filter boxes into filters. Returns null and an error message
    /// when something can't be read.
    /// </summary>
    public static RecordFilters? BuildFilters(
        string? setupFrom, string? setupThrough, string? minimum, string? maximum,
        IEnumerable<(Column Column, string? Value)> textFilters, string? forwarded,
        out string? error, CultureInfo? culture = null)
    {
        culture ??= CultureInfo.CurrentCulture;
        error = null;

        if (!ReadTime(setupFrom, endOfPeriod: false, out DateTime? from) ||
            !ReadTime(setupThrough, endOfPeriod: true, out DateTime? through))
        {
            error = $"Enter setup times like {TimeHint}, or leave them empty.";
            return null;
        }
        if (from > through)
        {
            error = "Setup from must be at or before setup through.";
            return null;
        }

        if (!ReadDuration(minimum, culture, out double? min) || !ReadDuration(maximum, culture, out double? max) || min > max)
        {
            error = "Enter nonnegative durations in seconds, with the minimum at or below the maximum.";
            return null;
        }

        var fields = textFilters
            .Select(field => (field.Column, Value: field.Value?.Trim() ?? ""))
            .Where(field => field.Value.Length > 0)
            .ToList();
        if (!string.IsNullOrEmpty(forwarded) && forwarded != ForwardedChoices[0])
            fields.Add((Column.Forwarded, forwarded));

        return new RecordFilters(from, through, min, max, fields.Count > 0 ? fields.ToArray() : null);
    }

    /// <summary>
    /// Reads a time typed in a filter box. A date alone means the whole day, and a time to the
    /// minute means the whole minute, so "through" filters include the end of that period.
    /// </summary>
    private static bool ReadTime(string? text, bool endOfPeriod, out DateTime? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text))
            return true;
        text = text.Trim();
        for (int index = 0; index < TimeFormats.Length; index++)
        {
            if (!DateTime.TryParseExact(text, TimeFormats[index], CultureInfo.InvariantCulture,
                DateTimeStyles.AllowWhiteSpaces, out DateTime parsed))
                continue;
            if (endOfPeriod)
            {
                TimeSpan period = TimeFormats[index] switch
                {
                    "yyyy-MM-dd" => TimeSpan.FromDays(1),
                    "yyyy-MM-dd HH:mm" or "yyyy-MM-dd'T'HH:mm" => TimeSpan.FromMinutes(1),
                    _ => TimeSpan.FromSeconds(1)
                };
                parsed = parsed.Add(period).AddTicks(-1);
            }
            value = parsed;
            return true;
        }
        return false;
    }

    private static bool ReadDuration(string? text, CultureInfo culture, out double? duration)
    {
        duration = null;
        if (string.IsNullOrWhiteSpace(text))
            return true;
        if ((!double.TryParse(text, NumberStyles.Float, culture, out double seconds) &&
             !double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out seconds)) ||
            !double.IsFinite(seconds) || seconds < 0)
            return false;
        duration = seconds;
        return true;
    }

    /// <summary>The status-bar summary under the table.</summary>
    public static string Summary(int shown, ImportResult imported) =>
        $"{shown:N0} of {imported.Rows.Count:N0} records  |  {imported.Files:N0} files read  |  " +
        $"{imported.Skipped:N0} skipped rows  |  {imported.Errors:N0} file errors" +
        (imported.Limited ? "  |  250,000-record import limit reached" : "");
}
