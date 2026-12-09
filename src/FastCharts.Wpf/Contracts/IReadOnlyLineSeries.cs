namespace FastCharts.Wpf.Contracts
{
    /// <summary>
    /// Read-only view of a line series: parallel X/Y arrays and a display name.
    /// </summary>
    public interface IReadOnlyLineSeries
    {
        /// <summary>Gets the X coordinates of the points.</summary>
        double[] X { get; }

        /// <summary>Gets the Y coordinates of the points, parallel to <see cref="X"/>.</summary>
        double[] Y { get; }

        /// <summary>Gets the series name shown in the legend.</summary>
        string Name { get; }
    }
}
