using System;

namespace FastCharts.Core.Primitives;

/// <summary>
/// Immutable point with double-precision coordinates.
/// </summary>
/// <param name="x">X coordinate.</param>
/// <param name="y">Y coordinate.</param>
public readonly struct PointD(double x, double y) : IEquatable<PointD>
{
    /// <summary>
    /// Gets the X coordinate.
    /// </summary>
    public double X { get; } = x;

    /// <summary>
    /// Gets the Y coordinate.
    /// </summary>
    public double Y { get; } = y;

    /// <inheritdoc />
    public bool Equals(PointD other)
    {
        return X.Equals(other.X) && Y.Equals(other.Y);
    }

    /// <inheritdoc />
    public override bool Equals(object? obj)
    {
        return obj is PointD other && Equals(other);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        unchecked
        {
            return (X.GetHashCode() * 397) ^ Y.GetHashCode();
        }
    }

    /// <summary>
    /// Determines whether two points are equal.
    /// </summary>
    public static bool operator ==(PointD left, PointD right)
    {
        return left.Equals(right);
    }

    /// <summary>
    /// Determines whether two points are not equal.
    /// </summary>
    public static bool operator !=(PointD left, PointD right)
    {
        return !left.Equals(right);
    }
}
