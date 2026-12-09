using FastCharts.Core.Primitives;

namespace FastCharts.Core.Colors
{
    /// <summary>
    /// A color at a position of a <see cref="ColorGradient"/>.
    /// </summary>
    /// <param name="position">Position along the gradient, 0 (start) to 1 (end).</param>
    /// <param name="color">Color at that position.</param>
    public readonly struct ColorStop(double position, ColorRgba color)
    {
        /// <summary>
        /// Gets the position along the gradient, 0 (start) to 1 (end).
        /// </summary>
        public double Position { get; } = position;

        /// <summary>
        /// Gets the color at <see cref="Position"/>.
        /// </summary>
        public ColorRgba Color { get; } = color;
    }
}
