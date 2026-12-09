using System.Collections.Generic;
using FastCharts.Core.Axes;
using FastCharts.Core.Series;

namespace FastCharts.Core.Abstractions;

/// <summary>
/// Read-only view of a chart: its axes and its series.
/// </summary>
public interface IChartModel
{
    /// <summary>
    /// Gets the axes of the chart.
    /// </summary>
    IReadOnlyList<AxisBase> Axes { get; }
    /// <summary>
    /// Gets the series of the chart.
    /// </summary>
    IReadOnlyList<SeriesBase> Series { get; }
}
