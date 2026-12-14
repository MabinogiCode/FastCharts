using FastCharts.Core.Abstractions;

namespace FastCharts.Core.Services;

/// <summary>
/// Service interface for handling chart interactions such as zooming and panning.
/// </summary>
public interface IInteractionService
{
    /// <summary>
    /// Performs zoom operation at specified center point with given scales (&gt; 1 zooms in, &lt; 1 zooms out),
    /// matching <see cref="Abstractions.IViewport.Zoom"/>.
    /// Honors both linear and non-linear (logarithmic) axes.
    /// </summary>
    void ZoomAt(
        IAxis<double> xAxis,
        IAxis<double> yAxis,
        IAxis<double>? yAxisSecondary,
        double scaleX,
        double scaleY,
        double centerDataX,
        double centerDataY);

    /// <summary>
    /// Performs pan operation by specified deltas in data coordinates.
    /// </summary>
    void Pan(
        IAxis<double> xAxis,
        IAxis<double> yAxis,
        IAxis<double>? yAxisSecondary,
        double deltaDataX,
        double deltaDataY);
}
