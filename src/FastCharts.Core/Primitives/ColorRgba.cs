using System;

namespace FastCharts.Core.Primitives;

/// <summary>
/// Immutable 8-bit-per-channel RGBA color.
/// </summary>
/// <param name="r">Red, 0-255.</param>
/// <param name="g">Green, 0-255.</param>
/// <param name="b">Blue, 0-255.</param>
/// <param name="a">Alpha, 0 (transparent) to 255 (opaque).</param>
public readonly struct ColorRgba(byte r, byte g, byte b, byte a = 255) : IEquatable<ColorRgba>
{
    /// <summary>
    /// Gets the red channel.
    /// </summary>
    public byte R { get; } = r;

    /// <summary>
    /// Gets the green channel.
    /// </summary>
    public byte G { get; } = g;

    /// <summary>
    /// Gets the blue channel.
    /// </summary>
    public byte B { get; } = b;

    /// <summary>
    /// Gets the alpha channel (255 = opaque).
    /// </summary>
    public byte A { get; } = a;

    /// <inheritdoc />
    public bool Equals(ColorRgba other)
    {
        return R == other.R && G == other.G && B == other.B && A == other.A;
    }

    /// <inheritdoc />
    public override bool Equals(object? obj)
    {
        return obj is ColorRgba other && Equals(other);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        return (R << 24) | (G << 16) | (B << 8) | A;
    }

    /// <summary>
    /// Determines whether two colors are equal.
    /// </summary>
    public static bool operator ==(ColorRgba left, ColorRgba right)
    {
        return left.Equals(right);
    }

    /// <summary>
    /// Determines whether two colors are not equal.
    /// </summary>
    public static bool operator !=(ColorRgba left, ColorRgba right)
    {
        return !left.Equals(right);
    }
}
