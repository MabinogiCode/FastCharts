using System;
using System.Globalization;
using FastCharts.Core.Utilities;

namespace FastCharts.Core.Formatting;

/// <summary>
/// Formats large numbers with compact suffixes (k, M, B, T).
/// </summary>
public sealed class CompactNumberFormatter : INumberFormatter
{
    private readonly CultureInfo _culture;
    private readonly int _digits;
    private readonly string _scaledFormat;
    private readonly string _smallFormat;
    private readonly double _minScaledFraction;

    /// <summary>
    /// Initializes a new instance of the <see cref="CompactNumberFormatter"/> class.
    /// </summary>
    public CompactNumberFormatter(int digits = 1, CultureInfo? culture = null)
    {
        if (digits < 0)
        {
            digits = 0;
        }

        _digits = digits;
        _culture = culture ?? CultureInfo.InvariantCulture;
        _scaledFormat = digits > 0 ? "0." + new string('#', digits) : "0";
        _smallFormat = digits > 0 ? "0." + new string('#', digits + 1) : "0";
        _minScaledFraction = Math.Pow(10.0, -digits);
    }

    /// <inheritdoc />
    public string Format(double value)
    {
        return FormatCore(value, double.NaN);
    }

    /// <summary>
    /// Formats <paramref name="value"/> with precision adapted to <paramref name="visibleSpan"/>
    /// so zoomed-in ranges and small magnitudes keep distinct, readable tick labels.
    /// </summary>
    public string Format(double value, double visibleSpan)
    {
        return FormatCore(value, visibleSpan);
    }

    private string FormatCore(double value, double visibleSpan)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            return value.ToString("G", _culture);
        }

        var hasSpan = !double.IsNaN(visibleSpan) && !double.IsInfinity(visibleSpan) && visibleSpan > 0;
        var av = Math.Abs(value);

        if (av >= 1e15)
        {
            return value.ToString("G3", _culture);
        }

        if (hasSpan && visibleSpan < 1e-6)
        {
            if (DoubleUtils.IsZero(av, 0.0))
            {
                return "0";
            }

            if (av < 1e-4)
            {
                return value.ToString("G4", _culture);
            }

            return value.ToString("G10", _culture);
        }

        if (av >= 1_000_000_000_000d && (!hasSpan || visibleSpan / 1_000_000_000_000d >= _minScaledFraction))
        {
            return (value / 1_000_000_000_000d).ToString(_scaledFormat, _culture) + "T";
        }

        if (av >= 1_000_000_000d && (!hasSpan || visibleSpan / 1_000_000_000d >= _minScaledFraction))
        {
            return (value / 1_000_000_000d).ToString(_scaledFormat, _culture) + "B";
        }

        if (av >= 1_000_000d && (!hasSpan || visibleSpan / 1_000_000d >= _minScaledFraction))
        {
            return (value / 1_000_000d).ToString(_scaledFormat, _culture) + "M";
        }

        if (av >= 1_000d && (!hasSpan || visibleSpan / 1_000d >= _minScaledFraction))
        {
            return (value / 1_000d).ToString(_scaledFormat, _culture) + "k";
        }

        if (hasSpan && visibleSpan < 0.1)
        {
            var decimals = Math.Min(12, Math.Max(_digits + 1, (int)Math.Ceiling(-Math.Log10(visibleSpan)) + 2));
            return value.ToString("0." + new string('#', decimals), _culture);
        }

        return value.ToString(_smallFormat, _culture);
    }
}
