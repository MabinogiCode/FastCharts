using System;
using System.Collections.Generic;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Helpers;
using FastCharts.Core.Primitives;

namespace FastCharts.Core.Axes.Ticks;

/// <summary>
/// Ticker that picks a "nice" step (1, 2, 5 times a power of ten) close to the requested spacing.
/// </summary>
public sealed class NiceTicker : ITicker<double>
{
    private const int MaxIterations = 10000;

    /// <inheritdoc />
    public IReadOnlyList<double> GetTicks(FRange range, double approxStep)
    {
        var list = new List<double>(8);
        if (!ValidationHelper.IsFinite(range.Min) || !ValidationHelper.IsFinite(range.Max) || range.Max <= range.Min)
        {
            return list;
        }

        var span = range.Max - range.Min;
        var req = approxStep;
        if (req <= 0 || !ValidationHelper.IsFinite(req))
        {
            req = double.IsInfinity(span)
                ? ((range.Max / 2.0) - (range.Min / 2.0)) / 2.5
                : span / 5.0;
        }

        var step = NiceTickerHelper.CalculateNiceStep(req);
        if (step <= 0 || !ValidationHelper.IsFinite(step))
        {
            return list;
        }

        var start = Math.Floor(range.Min / step) * step;
        if (!ValidationHelper.IsFinite(start))
        {
            start = range.Min;
        }

        var end = range.Max + (step * 0.5);
        var est = ((end - start) / step) + 2;
        if (est > 0 && est < 10000 && est > list.Capacity)
        {
            list.Capacity = (int)est;
        }

        var minBound = range.Min - (step * 0.25);
        var maxBound = range.Max + (step * 0.25);
        var prev = double.NegativeInfinity;

        for (var i = 0; i < MaxIterations; i++)
        {
            var v = start + (i * step);
            if (!ValidationHelper.IsFinite(v) || v > end)
            {
                break;
            }

            if (i > 0 && v <= prev)
            {
                break;
            }

            prev = v;
            if (v >= minBound && v <= maxBound)
            {
                list.Add(v);
            }

            if (list.Count > 1000)
            {
                break;
            }
        }

        return list;
    }

    /// <inheritdoc />
    public IReadOnlyList<double> GetMinorTicks(FRange range, IReadOnlyList<double> majorTicks)
    {
        var minors = new List<double>();
        if (majorTicks == null || majorTicks.Count < 2)
        {
            return minors;
        }

        var step = majorTicks[1] - majorTicks[0];
        if (step <= 0 || !ValidationHelper.IsFinite(step))
        {
            return minors;
        }

        var exp = Math.Floor(Math.Log10(step));
        var pow10 = Math.Pow(10, exp);
        if (pow10 <= 0 || !ValidationHelper.IsFinite(pow10))
        {
            return minors;
        }

        var m = step / pow10;
        int subdiv;
        if (m < 1.5)
        {
            subdiv = 5;
        }
        else if (m < 3)
        {
            subdiv = 4;
        }
        else if (m < 7)
        {
            subdiv = 5;
        }
        else
        {
            subdiv = 2;
        }

        var minorStep = step / subdiv;
        if (minorStep <= 0 || !ValidationHelper.IsFinite(minorStep))
        {
            return minors;
        }

        var start = Math.Floor((range.Min - step) / minorStep) * minorStep;
        var end = range.Max + step;
        var tol = minorStep * 1e-4;
        var minBound = range.Min - (minorStep * 0.25);
        var maxBound = range.Max + (minorStep * 0.25);
        var prev = double.NegativeInfinity;

        for (var i = 0; i < MaxIterations; i++)
        {
            var v = start + (i * minorStep);
            if (!ValidationHelper.IsFinite(v) || v > end)
            {
                break;
            }

            if (i > 0 && v <= prev)
            {
                break;
            }

            prev = v;
            if (IsNearAny(v, majorTicks, tol))
            {
                continue;
            }

            if (v >= minBound && v <= maxBound)
            {
                minors.Add(v);
            }

            if (minors.Count > 8000)
            {
                break;
            }
        }

        return minors;
    }

    private static bool IsNearAny(double value, IReadOnlyList<double> majors, double tolerance)
    {
        for (var i = 0; i < majors.Count; i++)
        {
            if (Math.Abs(majors[i] - value) <= tolerance)
            {
                return true;
            }
        }

        return false;
    }
}
