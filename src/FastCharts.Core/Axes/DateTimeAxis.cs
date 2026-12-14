using System;
using System.Globalization;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Axes.Ticks;
using FastCharts.Core.Formatting;
using FastCharts.Core.Helpers;
using FastCharts.Core.Primitives;
using FastCharts.Core.Scales;

namespace FastCharts.Core.Axes;

/// <summary>
/// Axis whose values are OLE Automation dates (see <c>DateTime.ToOADate</c>), with date-aware ticks and labels.
/// </summary>
public sealed class DateTimeAxis : AxisBase, IAxis<double>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DateTimeAxis"/> class covering the last seven days.
    /// </summary>
    public DateTimeAxis()
    {
        Scale = new LinearScale(0, 1, 0, 1);
        Ticker = new DateTicker();
        DataRange = new FRange(DateTime.Today.AddDays(-7).ToOADate(), DateTime.Today.ToOADate());
        VisibleRange = DataRange;
        LabelFormat = "yyyy-MM-dd";
        DateTimeFormatter = new AdaptiveDateTimeFormatter();
    }

    /// <inheritdoc />
    public IScale<double> Scale { get; private set; }

    /// <inheritdoc />
    public ITicker<double> Ticker { get; }

    /// <summary>
    /// Gets or sets the formatter that turns tick dates into labels (adaptive by default).
    /// </summary>
    public IDateTimeFormatter? DateTimeFormatter { get; set; }

    /// <inheritdoc />
    public override void UpdateScale(double pixelMin, double pixelMax)
    {
        if (IsInverted)
        {
            (pixelMin, pixelMax) = (pixelMax, pixelMin);
        }

        Scale = new LinearScale(VisibleRange.Min, VisibleRange.Max, pixelMin, pixelMax);
    }

    /// <inheritdoc />
    public override string? FormatValue(double value, FRange visibleRange)
    {
        if (!TryFromOADate(value, out var date))
        {
            return null;
        }

        var fmt = DateTimeFormatter;
        if (fmt is AdaptiveDateTimeFormatter)
        {
            return AdaptiveDateTimeFormatter.Format(date, visibleRange.Size);
        }

        if (fmt != null)
        {
            return fmt.Format(date);
        }

        return date.ToString(LabelFormat ?? "yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Sets the visible range from two dates.
    /// </summary>
    public void SetVisibleRange(DateTime min, DateTime max)
    {
        if (min > max)
        {
            (min, max) = (max, min);
        }

        var minOa = min.Year < 100 ? -657434.0 : min.ToOADate();
        var maxOa = max.Year < 100 ? -657434.0 : max.ToOADate();
        SetVisibleRange(minOa, maxOa);
    }

    /// <summary>
    /// Sets the visible range from two OLE Automation dates.
    /// </summary>
    public override void SetVisibleRange(double min, double max)
    {
        if (!ValidationHelper.IsFinite(min) || !ValidationHelper.IsFinite(max))
        {
            return;
        }

        if (min > max)
        {
            (min, max) = (max, min);
        }

        VisibleRange = new FRange(min, max);
    }

    /// <summary>
    /// Converts an OLE Automation date (the X unit of date axes) to a <see cref="DateTime"/>,
    /// returning false instead of throwing for values outside the supported range.
    /// </summary>
    public static bool TryFromOADate(double oaDate, out DateTime result)
    {
        if (double.IsNaN(oaDate) || oaDate <= -657435.0 || oaDate >= 2958466.0)
        {
            result = default;
            return false;
        }

        try
        {
            result = DateTime.FromOADate(oaDate);
            return true;
        }
        catch (ArgumentException)
        {
            result = default;
            return false;
        }
    }
}
