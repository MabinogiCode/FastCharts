namespace FastCharts.Core.Series
{
    /// <summary>
    /// Single band datum: an interval [YLow, YHigh] at X.
    /// </summary>
    public struct BandPoint
    {
        /// <summary>
        /// Gets or sets the X coordinate.
        /// </summary>
        public double X { get; set; }

        /// <summary>
        /// Gets or sets the lower Y bound of the band at this X.
        /// </summary>
        public double YLow { get; set; }

        /// <summary>
        /// Gets or sets the upper Y bound of the band at this X.
        /// </summary>
        public double YHigh { get; set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="BandPoint"/> struct.
        /// </summary>
        public BandPoint(double x, double yLow, double yHigh)
        {
            X = x;
            YLow = yLow;
            YHigh = yHigh;
        }
    }
}
