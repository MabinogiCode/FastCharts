using System.Collections.Generic;

namespace FastCharts.Core.Abstractions;

/// <summary>
/// Read-only series of points of a given type.
/// </summary>
public interface ISeries<out TPoint>
{
    /// <summary>
    /// Gets the points of the series.
    /// </summary>
    IReadOnlyList<TPoint> Data { get; }
}
