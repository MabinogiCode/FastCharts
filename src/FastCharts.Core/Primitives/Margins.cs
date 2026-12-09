namespace FastCharts.Core.Primitives
{
    /// <summary>
    /// Margins between the chart surface and the plot area (room for axes labels and titles), in surface units.
    /// </summary>
    public readonly struct Margins
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Margins"/> struct.
        /// </summary>
        public Margins(double left, double top, double right, double bottom)
        { Left = left; Top = top; Right = right; Bottom = bottom; }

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
        { left = Left; top = Top; right = Right; bottom = Bottom; }
    }
}
