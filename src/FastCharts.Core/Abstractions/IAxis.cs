using FastCharts.Core.Primitives;

namespace FastCharts.Core.Abstractions;

/// <summary>
/// Axis contract: a scale (value to pixel), a ticker (tick positions), the data and visible ranges, and a label format.
/// </summary>
public interface IAxis<T>
{
    /// <summary>
    /// Gets the scale that maps axis values to pixel positions and back.
    /// </summary>
    IScale<T> Scale { get; }
    /// <summary>
    /// Gets the ticker that produces major and minor tick positions.
    /// </summary>
    ITicker<T> Ticker { get; }
    /// <summary>
    /// Gets or sets the range covered by the data attached to this axis.
    /// </summary>
    FRange DataRange { get; set; }
    /// <summary>
    /// Gets or sets the range currently shown (the zoom/pan window).
    /// </summary>
    FRange VisibleRange { get; set; }
    /// <summary>
    /// Gets or sets the format string used for tick labels, or <c>null</c> for the axis default.
    /// </summary>
    string? LabelFormat { get; set; }
}
