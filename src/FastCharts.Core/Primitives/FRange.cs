using System;
using System.Globalization;

namespace FastCharts.Core.Primitives;

/// <summary>
/// Closed numeric range from <see cref="Min"/> to <see cref="Max"/>.
/// </summary>
public readonly struct FRange : IEquatable<FRange>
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

    /// <inheritdoc />
    public bool Equals(FRange other)
    {
        return Min.Equals(other.Min) && Max.Equals(other.Max);
    }

    /// <inheritdoc />
    public override bool Equals(object? obj)
    {
        return obj is FRange other && Equals(other);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        unchecked
        {
            return (Min.GetHashCode() * 397) ^ Max.GetHashCode();
        }
    }

    /// <summary>
    /// Determines whether two ranges are equal.
    /// </summary>
    public static bool operator ==(FRange left, FRange right)
    {
        return left.Equals(right);
    }

    /// <summary>
    /// Determines whether two ranges are not equal.
    /// </summary>
    public static bool operator !=(FRange left, FRange right)
    {
        return !left.Equals(right);
    }

    /// <summary>
    /// Returns the range formatted as <c>[min, max]</c> using invariant culture.
    /// </summary>
    public override string ToString()
    {
        return string.Format(CultureInfo.InvariantCulture, "[{0}, {1}]", Min, Max);
    }
}
