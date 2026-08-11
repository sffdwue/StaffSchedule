using System.Globalization;

namespace StaffSchedule.Shared.Domain;

/// <summary>
/// A start/end pair for a single shift, plus parsing for the text format used in the
/// original timesheet workbook (for example "11.00 AM - 3.00 PM", or "Off").
/// </summary>
public readonly record struct ShiftTimeRange(TimeOnly Start, TimeOnly End)
{
    /// <summary>Formats to match the workbook, e.g. "11.00 AM - 3.00 PM".</summary>
    public override string ToString() => $"{Format(Start)} - {Format(End)}";

    /// <summary>Short label used by the weekly grid, e.g. "10:30 AM" or "6:30 PM".</summary>
    public string ToShortLabel() => Start.ToString("h:mm tt", CultureInfo.InvariantCulture);

    private static string Format(TimeOnly t) =>
        t.ToString("h.mm tt", CultureInfo.InvariantCulture);

    /// <summary>
    /// Parses the workbook cell format. Returns false for "Off", blanks, or anything
    /// without a start-end separator — matching the IFERROR(...,0) behaviour of the sheet.
    /// </summary>
    public static bool TryParse(string? cell, out ShiftTimeRange range)
    {
        range = default;
        if (string.IsNullOrWhiteSpace(cell)) return false;

        // The workbook writes times as "11.00 AM"; normalise the dot to a colon.
        var normalised = cell.Replace('.', ':').Trim();

        var separator = normalised.IndexOf('-');
        if (separator <= 0) return false; // "Off" and friends land here.

        var startText = normalised[..separator].Trim();
        var endText = normalised[(separator + 1)..].Trim();

        if (!TryParseTime(startText, out var start)) return false;
        if (!TryParseTime(endText, out var end)) return false;

        range = new ShiftTimeRange(start, end);
        return true;
    }

    private static bool TryParseTime(string text, out TimeOnly time)
    {
        string[] formats = ["h:mm tt", "hh:mm tt", "H:mm", "HH:mm", "h tt", "hh tt"];
        return TimeOnly.TryParseExact(text, formats, CultureInfo.InvariantCulture,
                   DateTimeStyles.None, out time)
               || TimeOnly.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out time);
    }
}
