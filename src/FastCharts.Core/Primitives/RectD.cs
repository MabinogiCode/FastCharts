namespace FastCharts.Core.Primitives;

/// <summary>
/// Immutable rectangle with double-precision position and size.
/// </summary>
/// <param name="x">Left edge.</param>
/// <param name="y">Top edge.</param>
/// <param name="width">Width.</param>
/// <param name="height">Height.</param>
public readonly struct RectD(double x, double y, double width, double height)
{
    /// <summary>
    /// Gets the left edge.
    /// </summary>
    public double X { get; } = x;
    /// <summary>
    /// Gets the top edge.
    /// </summary>
    public double Y { get; } = y;
    /// <summary>
    /// Gets the width.
    /// </summary>
    public double Width { get; } = width;
    /// <summary>
    /// Gets the height.
    /// </summary>
    public double Height { get; } = height;
}
