namespace FastCharts.Core.Series
{
    /// <summary>
    /// Position of the vertical jump between two consecutive points of a step line.
    /// </summary>
    public enum StepMode
    {
        /// <summary>
        /// The previous value is held until the next X, then the line jumps vertically at the next X.
        /// </summary>
        Before,
        /// <summary>
        /// The line jumps vertically at the previous X, then holds the new value until the next X.
        /// </summary>
        After
    }
}
