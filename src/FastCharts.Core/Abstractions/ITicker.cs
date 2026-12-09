using System.Collections.Generic;

using FastCharts.Core.Primitives;

namespace FastCharts.Core.Abstractions;

/// <summary>
/// Produces tick positions for an axis.
/// </summary>
public interface ITicker<T>
{
    /// <summary>
    /// Returns the major ticks inside the range, spaced about <paramref name="approxStep"/> apart.
    /// </summary>
    IReadOnlyList<T> GetTicks(FRange range, double approxStep);
    /// <summary>
    /// Returns the minor ticks between the given major ticks.
    /// </summary>
    IReadOnlyList<T> GetMinorTicks(FRange range, IReadOnlyList<T> majorTicks);
}
