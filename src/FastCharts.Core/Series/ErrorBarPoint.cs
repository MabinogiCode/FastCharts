namespace FastCharts.Core.Series
{
    /// <summary>
    /// A single error bar datum with symmetric or asymmetric errors.
    /// </summary>
    public struct ErrorBarPoint
    {
        /// <summary>
        /// Gets or sets the X coordinate.
        /// </summary>
        public double X { get; set; }
        /// <summary>
        /// Gets or sets the central Y value.
        /// </summary>
        public double Y { get; set; }
        /// <summary>
        /// Gets or sets the error above the central value (also below it when <see cref="NegativeError"/> is not set).
        /// </summary>
        public double PositiveError { get; set; }
        /// <summary>
        /// Gets or sets the error below the central value, or <c>null</c> for a symmetric error.
        /// </summary>
        public double? NegativeError { get; set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="ErrorBarPoint"/> struct.
        /// </summary>
        public ErrorBarPoint(double x, double y, double positiveError, double? negativeError = null)
        {
            X = x; Y = y; PositiveError = positiveError; NegativeError = negativeError;
        }
    }
}
