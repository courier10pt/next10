using System.Globalization;

namespace Next.Store.Database;

/// <summary>
/// Dates are stored as TEXT, e.g. <c>2014-05-01 00:00:00</c> or <c>2023-06-14 08:01:25.9078743</c>
/// (the format written by System.Data.SQLite in the original application).
/// </summary>
public static class DbDates
{
    private const string Format = "yyyy-MM-dd HH:mm:ss.FFFFFFF";

    public static string? ToDb(DateTime? value) =>
        value?.ToString(Format, CultureInfo.InvariantCulture);

    public static DateTime? FromDb(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var result)
            ? result
            : null;
    }
}
