using FastCharts.Core.Abstractions;
using FastCharts.Core.Helpers;
using FastCharts.Core.Utilities;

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
        var span = _dataMax - _dataMin;
        double t;
        if (double.IsInfinity(span) && ValidationHelper.IsFinite(_dataMin) && ValidationHelper.IsFinite(_dataMax))
        {
            var halfSpan = (_dataMax / 2.0) - (_dataMin / 2.0);
            t = DoubleUtils.IsZero(halfSpan, 0.0) ? 0.0 : ((value / 2.0) - (_dataMin / 2.0)) / halfSpan;
        }
        else if (DoubleUtils.IsZero(span, 0.0) || double.IsNaN(span))
        {
            t = 0.0;
        }
        else
        {
            t = (value - _dataMin) / span;
        }

        return _pixelMin + (t * (_pixelMax - _pixelMin));
    }

    /// <inheritdoc />
    public double FromPixels(double px)
    {
        var pixelSpan = _pixelMax - _pixelMin;
        if (DoubleUtils.IsZero(pixelSpan, 0.0) || double.IsNaN(pixelSpan))
        {
            return _dataMin;
        }

        var t = (px - _pixelMin) / pixelSpan;
        var span = _dataMax - _dataMin;
        if (double.IsInfinity(span) && ValidationHelper.IsFinite(_dataMin) && ValidationHelper.IsFinite(_dataMax))
        {
            return 2.0 * ((_dataMin / 2.0) + (t * ((_dataMax / 2.0) - (_dataMin / 2.0))));
        }

        return _dataMin + (t * span);
    }
}
