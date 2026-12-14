using System;

namespace FastCharts.Core.Primitives;

/// <summary>
/// Margins between the chart surface and the plot area (room for axes labels and titles), in surface units.
/// </summary>
public readonly struct Margins : IEquatable<Margins>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Margins"/> struct.
    /// </summary>
    public Margins(double left, double top, double right, double bottom)
    {
        Left = left;
        Top = top;
        Right = right;
        Bottom = bottom;
    }

    /// <summary>
    /// Gets the left margin.
    /// </summary>
    public double Left { get; }

    /// <summary>
    /// Gets the top margin.
    /// </summary>
    public double Top { get; }

    /// <summary>
    /// Gets the right margin.
    /// </summary>
    public double Right { get; }

    /// <summary>
    /// Gets the bottom margin.
    /// </summary>
    public double Bottom { get; }

    /// <summary>
    /// Deconstructs the margins into left, top, right and bottom.
    /// </summary>
    public void Deconstruct(out double left, out double top, out double right, out double bottom)
    {
        left = Left;
        top = Top;
        right = Right;
        bottom = Bottom;
    }

    /// <inheritdoc />
    public bool Equals(Margins other)
    {
        return Left.Equals(other.Left) && Top.Equals(other.Top) && Right.Equals(other.Right) && Bottom.Equals(other.Bottom);
    }

    /// <inheritdoc />
    public override bool Equals(object? obj)
    {
        return obj is Margins other && Equals(other);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        unchecked
        {
            var hash = Left.GetHashCode();
            hash = (hash * 397) ^ Top.GetHashCode();
            hash = (hash * 397) ^ Right.GetHashCode();
            hash = (hash * 397) ^ Bottom.GetHashCode();
            return hash;
        }
    }

    /// <summary>
    /// Determines whether two margins are equal.
    /// </summary>
    public static bool operator ==(Margins left, Margins right)
    {
        return left.Equals(right);
    }

    /// <summary>
    /// Determines whether two margins are not equal.
    /// </summary>
    public static bool operator !=(Margins left, Margins right)
    {
        return !left.Equals(right);
    }
}
