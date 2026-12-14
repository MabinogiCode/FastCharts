using System;
using System.Globalization;
using FastCharts.Core.Helpers;
using FastCharts.Core.Primitives;
using FastCharts.Core.Utilities;

namespace FastCharts.Core.Axes;

/// <summary>
/// Base class of the axes: data range, visible range (zoom/pan window), coordinate transforms,
/// tick label formatting and minor tick/grid options.
/// </summary>
public abstract class AxisBase
{
    private FRange _visibleRange;
    private bool _isInverted;
    private string? _title;
    private string? _labelFormat;
    private bool _showMinorTicks = true;
    private bool _showMinorGrid = true;
    private double _minorGridOpacity = 0.4;

    /// <summary>
    /// Gets or sets the range covered by the data attached to this axis.
    /// </summary>
    public FRange DataRange { get; set; }

    /// <summary>
    /// Currently visible range. Raises <see cref="VisibleRangeChanged"/> when it changes,
    /// which enables cross-chart axis linking (see ChartLinkGroup) and automatic host redraws.
    /// </summary>
    public FRange VisibleRange
    {
        get => _visibleRange;
        set
        {
            if (DoubleUtils.AreExact(value.Min, _visibleRange.Min) && DoubleUtils.AreExact(value.Max, _visibleRange.Max))
            {
                return;
            }

            _visibleRange = value;
            VisibleRangeChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Raised after <see cref="VisibleRange"/> changes (zoom, pan, auto-fit, linked axes).
    /// </summary>
    public event EventHandler? VisibleRangeChanged;

    /// <summary>
    /// Raised when a display/configuration property of the axis changes (title, label format, minor ticks/grid, etc.).
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>
    /// Gets or sets the optional title displayed along this axis.
    /// </summary>
    public string? Title
    {
        get => _title;
        set
        {
            if (_title == value)
            {
                return;
            }

            _title = value;
            NotifyChanged();
        }
    }

    /// <summary>
    /// Gets or sets the .NET format string used for tick labels.
    /// </summary>
    public string? LabelFormat
    {
        get => _labelFormat;
        set
        {
            if (_labelFormat == value)
            {
                return;
            }

            _labelFormat = value;
            NotifyChanged();
        }
    }

    /// <summary>
    /// Gets or sets whether minor ticks are drawn.
    /// </summary>
    public bool ShowMinorTicks
    {
        get => _showMinorTicks;
        set
        {
            if (_showMinorTicks == value)
            {
                return;
            }

            _showMinorTicks = value;
            NotifyChanged();
        }
    }

    /// <summary>
    /// Gets or sets whether minor grid lines are drawn.
    /// </summary>
    public bool ShowMinorGrid
    {
        get => _showMinorGrid;
        set
        {
            if (_showMinorGrid == value)
            {
                return;
            }

            _showMinorGrid = value;
            NotifyChanged();
        }
    }

    /// <summary>
    /// Gets or sets the opacity of minor grid lines, 0 to 1 (default 0.4).
    /// </summary>
    public double MinorGridOpacity
    {
        get => _minorGridOpacity;
        set
        {
            if (DoubleUtils.AreExact(_minorGridOpacity, value))
            {
                return;
            }

            _minorGridOpacity = value;
            NotifyChanged();
        }
    }

    /// <summary>
    /// Gets or sets whether this axis is inverted (minimum at the high end, maximum at the low end;
    /// for example, a Y depth axis with zero at the top).
    /// </summary>
    public bool IsInverted
    {
        get => _isInverted;
        set
        {
            if (_isInverted == value)
            {
                return;
            }

            _isInverted = value;
            VisibleRangeChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Gets a value indicating whether this axis maps data values linearly to normalized positions.
    /// Override to return <c>false</c> in non-linear custom axes (such as logarithmic axes).
    /// </summary>
    public virtual bool IsLinear => true;

    /// <summary>
    /// Gets the default range assigned to this axis when cleared or reset with no data.
    /// </summary>
    public virtual FRange DefaultRange => new FRange(0, 1);

    /// <summary>
    /// Normalizes a candidate range to satisfy axis domain invariants (e.g. strictly positive bounds on logarithmic axes).
    /// </summary>
    public virtual FRange CoerceRange(FRange range)
    {
        return range;
    }

    /// <summary>
    /// Raises <see cref="Changed"/> to notify hosts that the axis appearance or configuration changed.
    /// </summary>
    protected void NotifyChanged()
    {
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AxisBase"/> class with a 0 to 1 range and the <c>"G"</c> label format.
    /// </summary>
    protected AxisBase()
    {
        DataRange = new FRange(0, 1);
        _visibleRange = new FRange(0, 1);
        _labelFormat = "G";
    }

    /// <summary>
    /// Rebuilds the scale so that the visible range maps onto the given pixel interval.
    /// </summary>
    public abstract void UpdateScale(double pixelMin, double pixelMax);

    /// <summary>
    /// Maps <paramref name="value"/> to a normalized position within <paramref name="range"/>
    /// (0 = range minimum, 1 = range maximum). Override in non-linear custom axes.
    /// </summary>
    public virtual double ToNormalized(FRange range, double value)
    {
        if (double.IsNaN(value))
        {
            return double.NaN;
        }

        var span = range.Max - range.Min;
        double t;
        if (double.IsInfinity(span) && ValidationHelper.IsFinite(range.Min) && ValidationHelper.IsFinite(range.Max))
        {
            var halfSpan = (range.Max / 2.0) - (range.Min / 2.0);
            t = DoubleUtils.IsZero(halfSpan, 0.0) ? 0.0 : ((value / 2.0) - (range.Min / 2.0)) / halfSpan;
        }
        else if (DoubleUtils.IsZero(span, 0.0) || double.IsNaN(span))
        {
            t = 0.0;
        }
        else
        {
            t = (value - range.Min) / span;
        }

        return _isInverted ? 1.0 - t : t;
    }

    /// <summary>
    /// Maps normalized position <paramref name="t"/> back to a data value within <paramref name="range"/>.
    /// Override in non-linear custom axes.
    /// </summary>
    public virtual double FromNormalized(FRange range, double t)
    {
        if (double.IsNaN(t))
        {
            return double.NaN;
        }

        if (_isInverted)
        {
            t = 1.0 - t;
        }

        var span = range.Max - range.Min;
        if (double.IsInfinity(span) && ValidationHelper.IsFinite(range.Min) && ValidationHelper.IsFinite(range.Max))
        {
            return 2.0 * ((range.Min / 2.0) + (t * ((range.Max / 2.0) - (range.Min / 2.0))));
        }

        return range.Min + (t * span);
    }

    /// <summary>
    /// Formats a tick value into a display label for the given visible range.
    /// Returns <c>null</c> when the value cannot be represented as a label and should be skipped.
    /// </summary>
    public virtual string? FormatValue(double value, FRange visibleRange)
    {
        return value.ToString(LabelFormat ?? "G", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Formats a tick value into a display label using the current <see cref="VisibleRange"/>.
    /// </summary>
    public string? FormatValue(double value)
    {
        return FormatValue(value, VisibleRange);
    }

    /// <summary>
    /// Updates the visible range with axis-appropriate validation.
    /// </summary>
    public virtual void SetVisibleRange(double min, double max)
    {
        if (!ValidationHelper.IsFinite(min) || !ValidationHelper.IsFinite(max))
        {
            return;
        }

        if (min > max)
        {
            (min, max) = (max, min);
        }

        if (Math.Abs(min - max) < double.Epsilon)
        {
            var eps = DoubleUtils.IsZero(min) ? 1e-6 : Math.Abs(min) * 1e-6;
            min -= eps;
            max += eps;
        }

        VisibleRange = new FRange(min, max);
    }
}
