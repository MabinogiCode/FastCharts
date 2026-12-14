using System;
using System.Globalization;
using FastCharts.Core.Utilities;

namespace FastCharts.Core.Formatting;

/// <summary>
/// Formats numbers in scientific notation, using clean powers of ten (<c>10^n</c>, <c>k×10^n</c>) when exact.
/// </summary>
public sealed class ScientificNumberFormatter : INumberFormatter
{
    private readonly string _mantissaFormat;

    /// <summary>
    /// Gets the magnitude from which scientific notation is used (default 1e6).
    /// </summary>
    public double UpperThreshold { get; }

    /// <summary>
    /// Gets the magnitude below which scientific notation is used (default 1e-3).
    /// </summary>
    public double LowerThreshold { get; }

    /// <summary>
    /// Gets the number of significant digits (default 3).
    /// </summary>
    public int SignificantDigits { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="ScientificNumberFormatter"/> class; invalid arguments fall back to the defaults.
    /// </summary>
    public ScientificNumberFormatter(int significantDigits = 3, double upperThreshold = 1e6, double lowerThreshold = 1e-3)
    {
        if (double.IsNaN(upperThreshold) || double.IsInfinity(upperThreshold) || upperThreshold <= 0)
        {
            upperThreshold = 1e6;
        }

        if (double.IsNaN(lowerThreshold) || double.IsInfinity(lowerThreshold) || lowerThreshold is <= 0 or >= 1)
        {
            lowerThreshold = 1e-3;
        }

        if (significantDigits < 1)
        {
            significantDigits = 3;
        }

        UpperThreshold = upperThreshold;
        LowerThreshold = lowerThreshold;
        SignificantDigits = significantDigits;
        var decimalPlaces = Math.Max(0, SignificantDigits - 1);
        _mantissaFormat = decimalPlaces > 0 ? $"F{decimalPlaces}" : "F0";
    }

    /// <inheritdoc />
    public string Format(double value)
    {
        if (double.IsNaN(value))
        {
            return "NaN";
        }

        if (double.IsPositiveInfinity(value))
        {
            return "∞";
        }

        if (double.IsNegativeInfinity(value))
        {
            return "-∞";
        }

        if (DoubleUtils.IsZero(value, 0.0))
        {
            return "0";
        }

        var abs = Math.Abs(value);
        var sign = value < 0 ? "-" : string.Empty;

        var exponent = (int)Math.Floor(Math.Log10(abs));
        var pow10 = Math.Pow(10, exponent);
        var multiplier = pow10 > 0 ? abs / pow10 : 0.0;
        const double tol = 1e-12;

        if (Math.Abs(abs - 1.0) < tol)
        {
            return sign + "1";
        }

        if (Math.Abs(multiplier - 1.0) < tol)
        {
            return sign + "10^" + exponent.ToString(CultureInfo.InvariantCulture);
        }

        var roundedMult = Math.Round(multiplier);
        if (Math.Abs(multiplier - roundedMult) < tol && roundedMult >= 2 && roundedMult <= 9)
        {
            return sign + roundedMult.ToString(CultureInfo.InvariantCulture) + "×10^" + exponent.ToString(CultureInfo.InvariantCulture);
        }

        var mantissaStr = multiplier.ToString(_mantissaFormat, CultureInfo.InvariantCulture);
        var expSign = exponent >= 0 ? "+" : "-";
        var expAbs = Math.Abs(exponent).ToString("00", CultureInfo.InvariantCulture);
        return sign + mantissaStr + "E" + expSign + expAbs;
    }
}
