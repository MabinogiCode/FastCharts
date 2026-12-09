namespace FastCharts.Core.Primitives
{
    /// <summary>
    /// Immutable point with double-precision coordinates.
    /// </summary>
    /// <param name="x">X coordinate.</param>
    /// <param name="y">Y coordinate.</param>
    public readonly struct PointD(double x, double y)
    {
        /// <summary>
        /// Gets the X coordinate.
        /// </summary>
        public double X { get; } = x;
        /// <summary>
        /// Gets the Y coordinate.
        /// </summary>
        public double Y { get; } = y;
    }
}
