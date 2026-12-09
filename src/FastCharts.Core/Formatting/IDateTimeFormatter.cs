using System;

namespace FastCharts.Core.Formatting
{
    /// <summary>
    /// Formats DateTime axis tick labels from OADate values.
    /// </summary>
    public interface IDateTimeFormatter
    {
        /// <summary>
        /// Formats a date as a tick label.
        /// </summary>
        string Format(DateTime value);
    }
}
