using System;
using System.Globalization;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Axes.Ticks;
using FastCharts.Core.Formatting;
using FastCharts.Core.Helpers;
using FastCharts.Core.Primitives;
using FastCharts.Core.Scales;

namespace FastCharts.Core.Axes;

/// <summary>
/// Logarithmic axis supporting exponential data scaling, proper logarithmic tick generation and formatting.
/// Values must be positive (&gt; 0) for logarithmic transformation; non-positive values are clamped to
/// <see cref="MinPositiveValue"/> while <see cref="double.NaN"/> is preserved.
/// </summary>
public sealed class LogarithmicAxis : AxisBase, IAxis<double>
{
    /// <summary>
    /// Smallest value accepted by logarithmic transforms; zero and negative values are clamped to it.
    /// </summary>
    public const double MinPositiveValue = 1e-300;

    private double _logBase;
    private INumberFormatter? _numberFormatter;

    /// <summary>
    /// Initializes a new instance of the <see cref="LogarithmicAxis"/> class.
    /// </summary>
    /// <param name="logBase">Logarithm base (default 10; must be finite and greater than 1).</param>
    public LogarithmicAxis(double logBase = 10.0)
    {
        if (!ValidationHelper.IsFinite(logBase) || logBase <= 1.0)
        {
            throw new ArgumentException("Logarithm base must be finite and greater than 1.", nameof(logBase));
        }

        _logBase = logBase;
        Scale = new LogarithmicScale(1.0, 100.0, 0, 1, _logBase);
        Ticker = new LogarithmicTicker(_logBase);
        DataRange = new FRange(1.0, 100.0);
        VisibleRange = new FRange(1.0, 100.0);
        _numberFormatter = new ScientificNumberFormatter();
        LabelFormat = "G3";
    }

    /// <summary>
    /// Gets or sets the logarithm base (must be finite and greater than 1).
    /// </summary>
    public double LogBase
    {
        get => _logBase;
        set
        {
            if (!ValidationHelper.IsFinite(value) || value <= 1.0)
            {
                throw new ArgumentException("Logarithm base must be finite and greater than 1.", nameof(value));
            }

            _logBase = value;
            Ticker = new LogarithmicTicker(_logBase);

            if (Scale is LogarithmicScale logScale)
            {
                Scale = new LogarithmicScale(
                    logScale.DataMin,
                    logScale.DataMax,
                    logScale.PixelMin,
                    logScale.PixelMax,
                    _logBase);
            }

            NotifyChanged();
        }
    }

    /// <inheritdoc />
    public override bool IsLinear => false;

    /// <inheritdoc />
    public override FRange DefaultRange => new FRange(1.0, 100.0);

    /// <inheritdoc />
    public override FRange CoerceRange(FRange range)
    {
        if (!ValidationHelper.IsFinite(range.Min) || !ValidationHelper.IsFinite(range.Max))
        {
            return DefaultRange;
        }

        var lo = Math.Min(range.Min, range.Max);
        var hi = Math.Max(range.Min, range.Max);
        if (hi <= MinPositiveValue)
        {
            return DefaultRange;
        }

        if (lo < MinPositiveValue)
        {
            // Keep a sensible positive floor instead of collapsing 300 decades down to 1e-300
            var decadeFloor = hi / (_logBase * _logBase);
            lo = Math.Max(MinPositiveValue, Math.Min(1.0, decadeFloor));
        }

        if (hi <= lo)
        {
            var expanded = lo * _logBase;
            hi = ValidationHelper.IsFinite(expanded) && expanded > lo ? expanded : double.MaxValue;
        }

        return new FRange(lo, hi);
    }

    /// <inheritdoc />
    public IScale<double> Scale { get; private set; }

    /// <inheritdoc />
    public ITicker<double> Ticker { get; private set; }

    /// <summary>
    /// Gets or sets the formatter of tick labels (scientific notation by default).
    /// </summary>
    public INumberFormatter? NumberFormatter
    {
        get => _numberFormatter;
        set
        {
            if (ReferenceEquals(_numberFormatter, value))
            {
                return;
            }

            _numberFormatter = value;
            NotifyChanged();
        }
    }

    /// <inheritdoc />
    public override void UpdateScale(double pixelMin, double pixelMax)
    {
        var minVal = ClampValue(VisibleRange.Min);
        var maxVal = ClampValue(VisibleRange.Max);
        if (maxVal <= minVal)
        {
            maxVal = Math.Min(double.MaxValue, minVal * _logBase);
        }

        if (IsInverted)
        {
            (pixelMin, pixelMax) = (pixelMax, pixelMin);
        }

        Scale = new LogarithmicScale(minVal, maxVal, pixelMin, pixelMax, _logBase);
    }

    /// <inheritdoc />
    public override double ToNormalized(FRange range, double value)
    {
        if (double.IsNaN(value))
        {
            return double.NaN;
        }

        if (double.IsPositiveInfinity(value))
        {
            return double.PositiveInfinity;
        }

        if (double.IsNegativeInfinity(value))
        {
            return double.NegativeInfinity;
        }

        var logMin = Math.Log(ClampValue(range.Min));
        var logMax = Math.Log(ClampValue(Math.Max(range.Max, range.Min)));
        var logSpan = logMax - logMin;
        if (logSpan <= 0 || double.IsNaN(logSpan))
        {
            return IsInverted ? 1.0 : 0.0;
        }

        var t = (Math.Log(ClampValue(value)) - logMin) / logSpan;
        return IsInverted ? 1.0 - t : t;
    }

    /// <inheritdoc />
    public override double FromNormalized(FRange range, double t)
    {
        if (double.IsNaN(t))
        {
            return double.NaN;
        }

        if (IsInverted)
        {
            t = 1.0 - t;
        }

        var logMin = Math.Log(ClampValue(range.Min));
        var logMax = Math.Log(ClampValue(Math.Max(range.Max, range.Min)));
        return Math.Exp(logMin + (t * (logMax - logMin)));
    }

    /// <inheritdoc />
    public override string? FormatValue(double value, FRange visibleRange)
    {
        return NumberFormatter != null
            ? NumberFormatter.Format(value)
            : value.ToString(LabelFormat ?? "G3", CultureInfo.InvariantCulture);
    }

    /// <inheritdoc />
    public override void SetVisibleRange(double min, double max)
    {
        if (!ValidationHelper.IsFinite(min) || !ValidationHelper.IsFinite(max))
        {
            return;
        }

        min = Math.Max(min, MinPositiveValue);
        max = Math.Max(max, MinPositiveValue);

        if (min > max)
        {
            (min, max) = (max, min);
        }

        if (Math.Abs(Math.Log(max / min, _logBase)) < 1e-12)
        {
            var expanded = min * _logBase;
            max = ValidationHelper.IsFinite(expanded) && expanded > min ? expanded : double.MaxValue;
        }

        VisibleRange = new FRange(min, max);
    }

    /// <summary>
    /// Sets the visible range using powers of the logarithm base (e.g., 0 to 3 gives 1 to 1000 for base 10).
    /// </summary>
    public void SetVisibleRangeByPowers(double minPower, double maxPower)
    {
        var min = Math.Pow(_logBase, minPower);
        var max = Math.Pow(_logBase, maxPower);
        SetVisibleRange(min, max);
    }

    /// <summary>
    /// Gets the visible range expressed as powers of the logarithm base.
    /// </summary>
    public (double MinPower, double MaxPower) GetVisibleRangePowers()
    {
        var minPower = Math.Log(ClampValue(VisibleRange.Min), _logBase);
        var maxPower = Math.Log(ClampValue(VisibleRange.Max), _logBase);
        return (minPower, maxPower);
    }

    /// <summary>
    /// Checks whether a value is finite and strictly positive.
    /// </summary>
    public static bool IsValidValue(double value)
    {
        return value > 0 && ValidationHelper.IsFinite(value);
    }

    /// <summary>
    /// Clamps a value to at least <see cref="MinPositiveValue"/> for logarithmic operations.
    /// </summary>
    public static double ClampValue(double value)
    {
        if (!IsValidValue(value))
        {
            return MinPositiveValue;
        }

        return Math.Max(value, MinPositiveValue);
    }
}
