using System;
using System.Collections.Generic;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Helpers;
using FastCharts.Core.Primitives;

namespace FastCharts.Core.Axes.Ticks;

/// <summary>
/// Ticker implementation for logarithmic axes that generates ticks at powers of the base
/// and intermediate linear subdivisions within each decade.
/// </summary>
public sealed class LogarithmicTicker : ITicker<double>
{
    private const int MaxIterations = 1000;
    private const int MaxMinorDecades = 5;

    private readonly double _logBase;
    private readonly double[] _linearSubdivisions;

    /// <summary>
    /// Initializes a new instance of the <see cref="LogarithmicTicker"/> class.
    /// </summary>
    /// <param name="logBase">Logarithm base (must be finite and greater than 1).</param>
    public LogarithmicTicker(double logBase = 10.0)
    {
        if (!ValidationHelper.IsFinite(logBase) || logBase <= 1.0)
        {
            throw new ArgumentException("Log base must be finite and greater than 1.", nameof(logBase));
        }

        _logBase = logBase;
        _linearSubdivisions = Math.Abs(_logBase - 10.0) < 1e-10
            ? new double[] { 2, 3, 4, 5, 6, 7, 8, 9 }
            : new double[] { (1.0 + _logBase) * 0.5 };
    }

    /// <summary>
    /// Gets the logarithm base used by this ticker.
    /// </summary>
    public double LogBase => _logBase;

    /// <inheritdoc />
    public IReadOnlyList<double> GetTicks(FRange range, double approxStep)
    {
        var ticks = new List<double>();
        if (!ValidationHelper.IsValidRange(range) || range.Min <= 0)
        {
            return ticks;
        }

        var minLog = Math.Log(range.Min, _logBase);
        var maxLog = Math.Log(range.Max, _logBase);
        if (!ValidationHelper.IsFinite(minLog) || !ValidationHelper.IsFinite(maxLog))
        {
            return ticks;
        }

        var startPower = Math.Floor(minLog);
        var endPower = Math.Ceiling(maxLog);
        var totalPowers = endPower - startPower;
        if (!ValidationHelper.IsFinite(totalPowers) || totalPowers < 0)
        {
            return ticks;
        }

        var maxTicks = 12;
        var powerStep = totalPowers > maxTicks ? Math.Ceiling(totalPowers / maxTicks) : 1.0;
        if (powerStep < 1.0 || !ValidationHelper.IsFinite(powerStep))
        {
            powerStep = 1.0;
        }

        for (var i = 0; i < MaxIterations; i++)
        {
            var power = startPower + (i * powerStep);
            if (power > endPower)
            {
                break;
            }

            var tickValue = Math.Pow(_logBase, power);
            if (ValidationHelper.IsFinite(tickValue) && tickValue >= range.Min && tickValue <= range.Max)
            {
                ticks.Add(tickValue);
            }
        }

        return ticks;
    }

    /// <inheritdoc />
    public IReadOnlyList<double> GetMinorTicks(FRange range, IReadOnlyList<double> majorTicks)
    {
        var minorTicks = new List<double>();
        if (!ValidationHelper.IsValidRange(range) || range.Min <= 0)
        {
            return minorTicks;
        }

        var minLog = Math.Log(range.Min, _logBase);
        var maxLog = Math.Log(range.Max, _logBase);
        if (!ValidationHelper.IsFinite(minLog) || !ValidationHelper.IsFinite(maxLog))
        {
            return minorTicks;
        }

        var startPower = Math.Floor(minLog);
        var endPower = Math.Ceiling(maxLog);
        if ((endPower - startPower) > MaxMinorDecades)
        {
            return minorTicks;
        }

        for (var power = startPower; power <= endPower; power += 1.0)
        {
            var basePower = Math.Pow(_logBase, power);
            if (!ValidationHelper.IsFinite(basePower))
            {
                continue;
            }

            for (var s = 0; s < _linearSubdivisions.Length; s++)
            {
                var tickValue = basePower * _linearSubdivisions[s];
                if (!ValidationHelper.IsFinite(tickValue) || tickValue < range.Min || tickValue > range.Max)
                {
                    continue;
                }

                if (majorTicks != null && IsNearAnyMajor(tickValue, majorTicks))
                {
                    continue;
                }

                minorTicks.Add(tickValue);
            }
        }

        minorTicks.Sort();
        return minorTicks;
    }

    private static bool IsNearAnyMajor(double tickValue, IReadOnlyList<double> majorTicks)
    {
        var tol = tickValue * 1e-10;
        for (var i = 0; i < majorTicks.Count; i++)
        {
            if (Math.Abs(majorTicks[i] - tickValue) <= tol)
            {
                return true;
            }
        }

        return false;
    }
}
