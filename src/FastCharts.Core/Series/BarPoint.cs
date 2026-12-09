namespace FastCharts.Core.Series
{
    /// <summary>
    /// Bar datum: X position, Y value, optional per-point width.
    /// </summary>
    public struct BarPoint
    {
        /// <summary>
        /// Gets or sets the X coordinate of the bar center.
        /// </summary>
        public double X { get; set; }
        /// <summary>
        /// Gets or sets the bar value (height from the baseline).
        /// </summary>
        public double Y { get; set; }
        /// <summary>
        /// Gets or sets the width of this bar, or <c>null</c> to use the series width.
        /// </summary>
        public double? Width { get; set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="BarPoint"/> struct.
        /// </summary>
        public BarPoint(double x, double y, double? width = null)
        {
            X = x; Y = y; Width = width;
        }
    }
}
