using System.Collections.Generic;
using FastCharts.Core.Primitives;

namespace FastCharts.Core.Abstractions;

/// <summary>
/// Visual theme: colors, line thicknesses and the series palette used when rendering a chart.
/// </summary>
public interface ITheme
{
    /// <summary>
    /// Gets the color of axis lines and ticks.
    /// </summary>
    ColorRgba AxisColor { get; }
    /// <summary>
    /// Gets the color of grid lines.
    /// </summary>
    ColorRgba GridColor { get; }
    /// <summary>
    /// Gets the color of tick labels and titles.
    /// </summary>
    ColorRgba LabelColor { get; }
    /// <summary>
    /// Gets the thickness of axis lines.
    /// </summary>
    double AxisThickness { get; }
    /// <summary>
    /// Gets the thickness of grid lines.
    /// </summary>
    double GridThickness { get; }
    /// <summary>
    /// Gets the length of tick marks.
    /// </summary>
    double TickLength { get; }
    /// <summary>
    /// Gets the font size of tick labels.
    /// </summary>
    double LabelTextSize { get; }
    /// <summary>
    /// Gets the color of the first series when no explicit color is set.
    /// </summary>
    ColorRgba PrimarySeriesColor { get; }
    /// <summary>
    /// Gets the colors assigned in turn to series without an explicit color.
    /// </summary>
    IReadOnlyList<ColorRgba> SeriesPalette { get; }
    /// <summary>
    /// Gets the background color of the plot area.
    /// </summary>
    ColorRgba PlotBackgroundColor { get; }
    /// <summary>
    /// Gets the background color of the whole drawing surface (outside the plot area).
    /// </summary>
    ColorRgba SurfaceBackgroundColor { get; }
}
