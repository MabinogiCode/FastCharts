namespace FastCharts.Core.Series
{
    /// <summary>
    /// Series kind for quick-plot APIs.
    /// </summary>
    public enum ChartKind
    {
        /// <summary>
        /// Line series.
        /// </summary>
        Line = 0,
        /// <summary>
        /// Area series filled down to a baseline.
        /// </summary>
        Area = 1,
        /// <summary>
        /// Scatter series (markers only).
        /// </summary>
        Scatter = 2,
        /// <summary>
        /// Bar series.
        /// </summary>
        Bar = 3,
        /// <summary>
        /// Step line series.
        /// </summary>
        StepLine = 4
    }
}
