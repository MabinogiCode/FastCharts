namespace FastCharts.Core.Primitives;

/// <summary>
/// Immutable margins around a rectangle, in surface units.
/// </summary>
/// <param name="left">Left margin.</param>
/// <param name="top">Top margin.</param>
/// <param name="right">Right margin.</param>
/// <param name="bottom">Bottom margin.</param>
public readonly struct Margin(double left, double top, double right, double bottom)
{
    /// <summary>
    /// Gets the left margin.
    /// </summary>
    public double Left { get; } = left;
    /// <summary>
    /// Gets the top margin.
    /// </summary>
    public double Top { get; } = top;
    /// <summary>
    /// Gets the right margin.
    /// </summary>
    public double Right { get; } = right;
    /// <summary>
    /// Gets the bottom margin.
    /// </summary>
    public double Bottom { get; } = bottom;
}
