using System;
using System.Globalization;

namespace FastCharts.Core.Formatting;

/// <summary>
/// Formats dates with a precision adapted to the visible span: time of day for short spans, then day, month, year.
/// </summary>
public sealed class AdaptiveDateTimeFormatter : IDateTimeFormatter
{
    /// <summary>
    /// Gets or sets the visible time span in days, used when calling <see cref="Format(DateTime)"/>.
    /// </summary>
    public double VisibleSpanDaysHint { get; set; } = 1.0;

    /// <inheritdoc />
    public string Format(DateTime value)
    {
        return Format(value, VisibleSpanDaysHint);
    }

    /// <summary>
    /// Formats <paramref name="value"/> using an explicit visible span in days without mutating instance state.
    /// </summary>
    public static string Format(DateTime value, double visibleSpanDays)
    {
        if (visibleSpanDays <= (1.0 / 24.0))
        {
            return value.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        }

        if (visibleSpanDays <= 2.0)
        {
            return value.ToString("HH:mm\nMMM d", CultureInfo.InvariantCulture);
        }

        if (visibleSpanDays <= 40.0)
        {
            return value.ToString("MMM d", CultureInfo.InvariantCulture);
        }

        if (visibleSpanDays <= 800.0)
        {
            return value.ToString("MMM yyyy", CultureInfo.InvariantCulture);
        }

        return value.ToString("yyyy", CultureInfo.InvariantCulture);
    }
}
