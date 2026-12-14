using System;

namespace FastCharts.Core.Primitives;

/// <summary>
/// Plot rectangle inside a chart surface (same units as the surface: pixels or DIPs).
/// </summary>
public readonly struct PlotArea : IEquatable<PlotArea>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PlotArea"/> struct. Negative sizes are clamped to zero.
    /// </summary>
    public PlotArea(double left, double top, double width, double height)
    {
        Left = left;
        Top = top;
        Width = width < 0 ? 0 : width;
        Height = height < 0 ? 0 : height;
    }

    /// <summary>
    /// Gets the left edge.
    /// </summary>
    public double Left { get; }

    /// <summary>
    /// Gets the top edge.
    /// </summary>
    public double Top { get; }

    /// <summary>
    /// Gets the width.
    /// </summary>
    public double Width { get; }

    /// <summary>
    /// Gets the height.
    /// </summary>
    public double Height { get; }

    /// <summary>
    /// Gets the right edge (<c>Left + Width</c>).
    /// </summary>
    public double Right => Left + Width;

    /// <summary>
    /// Gets the bottom edge (<c>Top + Height</c>).
    /// </summary>
    public double Bottom => Top + Height;

    /// <summary>
    /// True when there is no room left to draw the plot.
    /// </summary>
    public bool IsEmpty => Width <= 0 || Height <= 0;

    /// <inheritdoc />
    public bool Equals(PlotArea other)
    {
        return Left.Equals(other.Left) && Top.Equals(other.Top) && Width.Equals(other.Width) && Height.Equals(other.Height);
    }

    /// <inheritdoc />
    public override bool Equals(object? obj)
    {
        return obj is PlotArea other && Equals(other);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        unchecked
        {
            var hash = Left.GetHashCode();
            hash = (hash * 397) ^ Top.GetHashCode();
            hash = (hash * 397) ^ Width.GetHashCode();
            hash = (hash * 397) ^ Height.GetHashCode();
            return hash;
        }
    }

    /// <summary>
    /// Determines whether two plot areas are equal.
    /// </summary>
    public static bool operator ==(PlotArea left, PlotArea right)
    {
        return left.Equals(right);
    }

    /// <summary>
    /// Determines whether two plot areas are not equal.
    /// </summary>
    public static bool operator !=(PlotArea left, PlotArea right)
    {
        return !left.Equals(right);
    }
}
