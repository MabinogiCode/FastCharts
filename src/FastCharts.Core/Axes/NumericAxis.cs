using System;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Axes.Ticks;
using FastCharts.Core.Formatting;
using FastCharts.Core.Primitives;
using FastCharts.Core.Scales;
using FastCharts.Core.Utilities;

namespace FastCharts.Core.Axes;

/// <summary>
/// Linear numeric axis with "nice" ticks.
/// </summary>
public sealed class NumericAxis : AxisBase, IAxis<double>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NumericAxis"/> class.
    /// </summary>
    public NumericAxis()
    {
        Scale = new LinearScale(0, 1, 0, 1);
        Ticker = new NiceTicker();
        DataRange = new FRange(0, 1);
        VisibleRange = new FRange(0, 1);
        NumberFormatter = new CompactNumberFormatter();
    }

    /// <inheritdoc />
    public IScale<double> Scale { get; private set; }
    /// <inheritdoc />
    public ITicker<double> Ticker { get; }
    /// <summary>
    /// Gets or sets the formatter of tick labels, or <c>null</c> to use <see cref="AxisBase.LabelFormat"/>.
    /// </summary>
    public INumberFormatter? NumberFormatter { get; set; }

    /// <inheritdoc />
    public override void UpdateScale(double pixelMin, double pixelMax)
    {
        Scale = new LinearScale(VisibleRange.Min, VisibleRange.Max, pixelMin, pixelMax);
    }

    /// <summary>
    /// Updates the visible range. Guards against NaN, inverted or zero-length ranges.
    /// </summary>
    public void SetVisibleRange(double min, double max)
    {
        if (double.IsNaN(min) || double.IsNaN(max))
        {
            return;
        }

        if (min > max)
        {
            (min, max) = (max, min);
        }

        // Avoid zero-length range (bad for scales)
        if (Math.Abs(min - max) < double.Epsilon)
        {
            var eps = DoubleUtils.IsZero(min) ? 1e-6 : Math.Abs(min) * 1e-6;
            min -= eps;
            max += eps;
        }

        VisibleRange = new FRange(min, max);
    }
}
