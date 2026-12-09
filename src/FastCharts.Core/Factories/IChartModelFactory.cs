using FastCharts.Core.Abstractions;
using FastCharts.Core.Axes;
using FastCharts.Core.Services;

namespace FastCharts.Core.Factories
{
    /// <summary>
    /// Factory for creating and configuring chart models.
    /// </summary>
    public interface IChartModelFactory
    {
        /// <summary>
        /// Creates a chart model with default axes, theme and behaviors.
        /// </summary>
        ChartModel CreateDefault();
        /// <summary>
        /// Creates a chart model from the given configuration.
        /// </summary>
        ChartModel CreateWithConfiguration(ChartConfiguration configuration);
    }
}