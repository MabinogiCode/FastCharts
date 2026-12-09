using FastCharts.Core.Primitives;

namespace FastCharts.Core.Abstractions;

/// <summary>
/// Visible data window of a chart (X and Y ranges) with zoom and pan operations.
/// </summary>
public interface IViewport
{
    /// <summary>
    /// Gets the visible X range.
    /// </summary>
    FRange X { get; }
    /// <summary>
    /// Gets the visible Y range.
    /// </summary>
    FRange Y { get; }
    /// <summary>
    /// Sets both visible ranges.
    /// </summary>
    void SetVisible(FRange x, FRange y);
    /// <summary>
    /// Scales the visible ranges by the given factors around a pivot expressed in data coordinates.
    /// </summary>
    void Zoom(double scaleX, double scaleY, PointD pivotData);
    /// <summary>
    /// Shifts the visible ranges by the given deltas in data units.
    /// </summary>
    void Pan(double dxData, double dyData);
}
