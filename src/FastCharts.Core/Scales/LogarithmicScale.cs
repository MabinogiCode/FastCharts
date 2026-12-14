using System;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Helpers;
using FastCharts.Core.Utilities;

namespace FastCharts.Core.Scales;

/// <summary>
/// Logarithmic scale implementation for mapping between logarithmic data space and pixel space.
/// </summary>
public sealed class LogarithmicScale : IScale<double>
{
    private readonly double _logBase;
    private readonly double _logDataMin;
    private readonly double _logDataMax;
    private readonly double _logDataSpan;
    private readonly double _pixelSpan;

    /// <summary>
    /// Initializes a new instance of the <see cref="LogarithmicScale"/> class; throws when data bounds are non-positive/non-finite or base is invalid.
    /// </summary>
    public LogarithmicScale(double dataMin, double dataMax, double pixelMin, double pixelMax, double logBase = 10.0)
    {
        if (!ValidationHelper.IsFinite(dataMin) || !ValidationHelper.IsFinite(dataMax) || dataMin <= 0 || dataMax <= 0)
        {
            throw new ArgumentException("Logarithmic scale requires positive finite data values.");
        }

        if (!ValidationHelper.IsFinite(logBase) || logBase <= 1.0)
        {
            throw new ArgumentException("Log base must be finite and greater than 1.", nameof(logBase));
        }

        DataMin = dataMin;
        DataMax = dataMax;
        PixelMin = pixelMin;
        PixelMax = pixelMax;
        _logBase = logBase;

        _logDataMin = Math.Log(dataMin, _logBase);
        _logDataMax = Math.Log(dataMax, _logBase);
        _logDataSpan = _logDataMax - _logDataMin;
        _pixelSpan = pixelMax - pixelMin;

        if (Math.Abs(_logDataSpan) < double.Epsilon)
        {
            _logDataSpan = 1.0;
        }
    }

    /// <summary>
    /// Gets the lower data bound.
    /// </summary>
    public double DataMin { get; }

    /// <summary>
    /// Gets the upper data bound.
    /// </summary>
    public double DataMax { get; }

    /// <summary>
    /// Gets the pixel position of the lower data bound.
    /// </summary>
    public double PixelMin { get; }

    /// <summary>
    /// Gets the pixel position of the upper data bound.
    /// </summary>
    public double PixelMax { get; }

    /// <summary>
    /// Gets the logarithm base used by this scale.
    /// </summary>
    public double LogBase => _logBase;

    /// <summary>
    /// Gets the data range in log space.
    /// </summary>
    public (double Min, double Max) LogDataRange => (_logDataMin, _logDataMax);

    /// <inheritdoc />
    public double ToPixels(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            return double.NaN;
        }

        if (value <= 0)
        {
            return PixelMin;
        }

        var logValue = Math.Log(value, _logBase);
        var normalizedPosition = (logValue - _logDataMin) / _logDataSpan;
        return PixelMin + (normalizedPosition * _pixelSpan);
    }

    /// <inheritdoc />
    public double FromPixels(double px)
    {
        if (double.IsNaN(px) || double.IsInfinity(px))
        {
            return double.NaN;
        }

        if (DoubleUtils.IsZero(_pixelSpan, 0.0))
        {
            return DataMin;
        }

        var normalizedPosition = (px - PixelMin) / _pixelSpan;
        var logValue = _logDataMin + (normalizedPosition * _logDataSpan);
        return Math.Pow(_logBase, logValue);
    }

    /// <summary>
    /// Clamps a data value to the valid range of this scale.
    /// </summary>
    public double ClampData(double dataValue)
    {
        var lo = Math.Min(DataMin, DataMax);
        var hi = Math.Max(DataMin, DataMax);
        return Math.Max(lo, Math.Min(hi, dataValue));
    }

    /// <summary>
    /// Clamps a pixel value to the valid range of this scale, honoring inverted pixel ranges.
    /// </summary>
    public double ClampPixel(double pixelValue)
    {
        var lo = Math.Min(PixelMin, PixelMax);
        var hi = Math.Max(PixelMin, PixelMax);
        return Math.Max(lo, Math.Min(hi, pixelValue));
    }
}
