using FastCharts.Core.Abstractions;
using FastCharts.Core.Axes;

namespace FastCharts.Core.Factories
{
    /// <summary>
    /// Configuration for ChartModel creation.
    /// </summary>
    public class ChartConfiguration
    {
        /// <summary>
        /// Gets or sets the X axis to use instead of the default one.
        /// </summary>
        public IAxis<double>? XAxis { get; set; }
        /// <summary>
        /// Gets or sets the Y axis to use instead of the default one.
        /// </summary>
        public IAxis<double>? YAxis { get; set; }
        /// <summary>
        /// Gets or sets the theme to apply.
        /// </summary>
        public ITheme? Theme { get; set; }
        /// <summary>
        /// Gets or sets the chart title.
        /// </summary>
        public string? Title { get; set; }
        /// <summary>
        /// Gets or sets whether the default interaction behaviors are added (default <c>true</c>).
        /// </summary>
        public bool AutoConfigureBehaviors { get; set; } = true;
    }
}