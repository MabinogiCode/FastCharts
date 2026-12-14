using System;
using System.Globalization;

namespace FastCharts.Core.Formatting;

/// <summary>
/// Formats large numbers with compact suffixes (k, M, B, T).
/// </summary>
public sealed class CompactNumberFormatter : INumberFormatter
{
    private readonly CultureInfo _culture;
    private readonly string _scaledFormat;
    private readonly string _smallFormat;

    /// <summary>
    /// Initializes a new instance of the <see cref="CompactNumberFormatter"/> class.
    /// </summary>
    public CompactNumberFormatter(int digits = 1, CultureInfo? culture = null)
    {
        if (digits < 0)
        {
            digits = 0;
        }

        _culture = culture ?? CultureInfo.InvariantCulture;
        _scaledFormat = digits > 0 ? "0." + new string('#', digits) : "0";
        _smallFormat = digits > 0 ? "0." + new string('#', digits + 1) : "0";
    }

    /// <inheritdoc />
    public string Format(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            return value.ToString("G", _culture);
        }

        var av = Math.Abs(value);
        if (av >= 1e15)
        {
            return value.ToString("G3", _culture);
        }

        if (av >= 1_000_000_000_000d)
        {
            return (value / 1_000_000_000_000d).ToString(_scaledFormat, _culture) + "T";
        }

        if (av >= 1_000_000_000d)
        {
            return (value / 1_000_000_000d).ToString(_scaledFormat, _culture) + "B";
        }

        if (av >= 1_000_000d)
        {
            return (value / 1_000_000d).ToString(_scaledFormat, _culture) + "M";
        }

        if (av >= 1_000d)
        {
            return (value / 1_000d).ToString(_scaledFormat, _culture) + "k";
        }

        return value.ToString(_smallFormat, _culture);
    }
}
