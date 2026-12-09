namespace FastCharts.Core.Series
{
    /// <summary>
    /// Stacked bar datum containing segment array.
    /// </summary>
    public struct StackedBarPoint
    {
        /// <summary>
        /// Gets or sets the X coordinate of the stack center.
        /// </summary>
        public double X { get; set; }
        /// <summary>
        /// Gets or sets the stacked segment values, bottom to top.
        /// </summary>
        public double[] Values { get; set; }
        /// <summary>
        /// Gets or sets the width of this stack, or <c>null</c> to use the series width.
        /// </summary>
        public double? Width { get; set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="StackedBarPoint"/> class.
        /// </summary>
        public StackedBarPoint(double x, double[] values, double? width = null)
        {
            X = x; Values = values; Width = width;
        }
    }
}
