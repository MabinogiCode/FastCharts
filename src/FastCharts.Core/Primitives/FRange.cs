namespace FastCharts.Core.Primitives;

/// <summary>
/// Closed numeric range from <see cref="Min"/> to <see cref="Max"/>.
/// </summary>
public readonly struct FRange
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FRange"/> struct.
    /// </summary>
    public FRange(double min, double max)
    {
        Min = min;
        Max = max;
    }

    /// <summary>
    /// Gets the lower bound.
    /// </summary>
    public double Min { get; }
    /// <summary>
    /// Gets the upper bound.
    /// </summary>
    public double Max { get; }
    /// <summary>
    /// Gets the width of the range (<c>Max - Min</c>).
    /// </summary>
    public double Size => Max - Min;

    /// <summary>
    /// Returns whether the value lies inside the range, bounds included.
    /// </summary>
    public bool Contains(double v)
    {
        return v >= Min && v <= Max;
    }

    /// <summary>
    /// Returns the range formatted as <c>[min, max]</c>.
    /// </summary>
    public override string ToString()
    {
        return $"[{Min}, {Max}]";
    }
}
