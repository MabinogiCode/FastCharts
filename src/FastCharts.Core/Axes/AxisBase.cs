using System;

using FastCharts.Core.Primitives;
using FastCharts.Core.Utilities;

namespace FastCharts.Core.Axes;

/// <summary>
/// Base class of the axes: data range, visible range (zoom/pan window), label format and minor tick/grid options.
/// </summary>
public abstract class AxisBase
{
    private FRange _visibleRange;

    /// <summary>
    /// Gets or sets the range covered by the data attached to this axis.
    /// </summary>
    public FRange DataRange { get; set; }

    /// <summary>
    /// Currently visible range. Raises <see cref="VisibleRangeChanged"/> when it actually
    /// changes, which enables cross-chart axis linking (see ChartLinkGroup).
    /// </summary>
    public FRange VisibleRange
    {
        get => _visibleRange;
        set
        {
            if (DoubleUtils.AreRelativelyEqual(value.Min, _visibleRange.Min) && DoubleUtils.AreRelativelyEqual(value.Max, _visibleRange.Max))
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
    /// Gets or sets the .NET format string used for tick labels.
    /// </summary>
    public string? LabelFormat { get; set; }

    /// <summary>
    /// Gets or sets whether minor ticks are drawn.
    /// </summary>
    public bool ShowMinorTicks { get; set; } = true;

    /// <summary>
    /// Gets or sets whether minor grid lines are drawn.
    /// </summary>
    public bool ShowMinorGrid { get; set; } = true;

    /// <summary>
    /// Gets or sets the opacity of minor grid lines, 0 to 1 (default 0.4).
    /// </summary>
    public double MinorGridOpacity { get; set; } = 0.4;

    /// <summary>
    /// Initializes a new instance of the <see cref="AxisBase"/> class with a 0 to 1 range and the <c>"G"</c> label format.
    /// </summary>
    protected AxisBase()
    {
        DataRange = new FRange(0, 1);
        _visibleRange = new FRange(0, 1);
        LabelFormat = "G";
    }

    /// <summary>
    /// Rebuilds the scale so that the visible range maps onto the given pixel interval.
    /// </summary>
    public abstract void UpdateScale(double pixelMin, double pixelMax);
}
