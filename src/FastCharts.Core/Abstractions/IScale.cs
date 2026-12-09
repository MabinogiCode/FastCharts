namespace FastCharts.Core.Abstractions;

/// <summary>
/// Maps axis values to pixel positions and back.
/// </summary>
public interface IScale<T>
{
    /// <summary>
    /// Converts an axis value to a pixel coordinate.
    /// </summary>
    double ToPixels(T value);
    /// <summary>
    /// Converts a pixel coordinate back to an axis value.
    /// </summary>
    T FromPixels(double px);
}
