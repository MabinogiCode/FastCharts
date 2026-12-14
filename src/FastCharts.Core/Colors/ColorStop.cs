using System;
using FastCharts.Core.Primitives;

namespace FastCharts.Core.Colors;

/// <summary>
/// A color at a position of a <see cref="ColorGradient"/>.
/// </summary>
/// <param name="position">Position along the gradient, 0 (start) to 1 (end).</param>
/// <param name="color">Color at that position.</param>
public readonly struct ColorStop(double position, ColorRgba color) : IEquatable<ColorStop>
{
    /// <summary>
    /// Gets the position along the gradient, 0 (start) to 1 (end).
    /// </summary>
    public double Position { get; } = position;

    /// <summary>
    /// Gets the color at <see cref="Position"/>.
    /// </summary>
    public ColorRgba Color { get; } = color;

    /// <inheritdoc />
    public bool Equals(ColorStop other)
    {
        return Position.Equals(other.Position) && Color.Equals(other.Color);
    }

    /// <inheritdoc />
    public override bool Equals(object? obj)
    {
        return obj is ColorStop other && Equals(other);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        unchecked
        {
            return (Position.GetHashCode() * 397) ^ Color.GetHashCode();
        }
    }

    /// <summary>
    /// Determines whether two color stops are equal.
    /// </summary>
    public static bool operator ==(ColorStop left, ColorStop right)
    {
        return left.Equals(right);
    }

    /// <summary>
    /// Determines whether two color stops are not equal.
    /// </summary>
    public static bool operator !=(ColorStop left, ColorStop right)
    {
        return !left.Equals(right);
    }
}
