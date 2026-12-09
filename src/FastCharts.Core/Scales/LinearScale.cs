using FastCharts.Core.Abstractions;

namespace FastCharts.Core.Scales;

/// <summary>
/// Linear mapping between a data interval and a pixel interval.
/// </summary>
public sealed class LinearScale : IScale<double>
{
    private readonly double _dataMin;
    private readonly double _dataMax;
    private readonly double _pixelMin;
    private readonly double _pixelMax;

    /// <summary>
    /// Initializes a new instance of the <see cref="LinearScale"/> class.
    /// </summary>
    public LinearScale(double dataMin, double dataMax, double pixelMin, double pixelMax)
    {
        _dataMin = dataMin;
        _dataMax = dataMax;
        _pixelMin = pixelMin;
        _pixelMax = pixelMax;
    }

    /// <inheritdoc />
    public double ToPixels(double value)
    {
        var t = (value - _dataMin) / (_dataMax - _dataMin);
        return _pixelMin + t * (_pixelMax - _pixelMin);
    }

    /// <inheritdoc />
    public double FromPixels(double px)
    {
        var t = (px - _pixelMin) / (_pixelMax - _pixelMin);
        return _dataMin + t * (_dataMax - _dataMin);
    }
}
