using System;
using System.Collections.Generic;
using FastCharts.Core.Helpers;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;

namespace FastCharts.Core.Finance;

/// <summary>
/// Financial indicators producing ready-to-add chart series.
/// All overloads accepting <see cref="OhlcSeries"/> use the Close price.
/// </summary>
public static class Indicators
{
    /// <summary>
    /// Simple Moving Average. The output starts at the first index where a full
    /// window is available (period - 1), so no partial averages are emitted.
    /// Non-finite values are isolated to windows containing them without poisoning subsequent windows.
    /// </summary>
    /// <param name="source">Input points (sorted by X).</param>
    /// <param name="period">Window size (&gt;= 1).</param>
    /// <param name="title">Optional title (default "SMA {period}").</param>
    /// <returns>Line series of the moving average.</returns>
    public static LineSeries Sma(IReadOnlyList<PointD> source, int period, string? title = null)
    {
        ValidateInput(source, period);

        var result = new List<PointD>(Math.Max(0, source.Count - period + 1));
        var sum = 0.0;
        var invalidCount = 0;

        for (var i = 0; i < source.Count; i++)
        {
            var incoming = source[i].Y;
            if (ValidationHelper.IsFinite(incoming))
            {
                sum += incoming;
            }
            else
            {
                invalidCount++;
            }

            if (i >= period)
            {
                var outgoing = source[i - period].Y;
                if (ValidationHelper.IsFinite(outgoing))
                {
                    sum -= outgoing;
                }
                else
                {
                    invalidCount--;
                }
            }

            if (i >= period - 1)
            {
                var avg = invalidCount > 0 ? double.NaN : sum / period;
                result.Add(new PointD(source[i].X, avg));
            }
        }

        return new LineSeries(result) { Title = title ?? $"SMA {period}" };
    }

    /// <summary>
    /// Simple Moving Average over an OHLC series' Close prices.
    /// </summary>
    public static LineSeries Sma(OhlcSeries source, int period, string? title = null)
    {
        return Sma(ToClosePoints(source), period, title);
    }

    /// <summary>
    /// Exponential Moving Average (smoothing factor 2 / (period + 1)),
    /// seeded with the SMA of the first window.
    /// </summary>
    public static LineSeries Ema(IReadOnlyList<PointD> source, int period, string? title = null)
    {
        ValidateInput(source, period);

        var result = new List<PointD>(Math.Max(0, source.Count - period + 1));

        if (source.Count >= period)
        {
            var seed = 0.0;
            for (var i = 0; i < period; i++)
            {
                seed += source[i].Y;
            }

            seed /= period;
            result.Add(new PointD(source[period - 1].X, seed));

            var alpha = 2.0 / (period + 1);
            var ema = seed;

            for (var i = period; i < source.Count; i++)
            {
                ema = ((source[i].Y - ema) * alpha) + ema;
                result.Add(new PointD(source[i].X, ema));
            }
        }

        return new LineSeries(result) { Title = title ?? $"EMA {period}" };
    }

    /// <summary>
    /// Exponential Moving Average over an OHLC series' Close prices.
    /// </summary>
    public static LineSeries Ema(OhlcSeries source, int period, string? title = null)
    {
        return Ema(ToClosePoints(source), period, title);
    }

    /// <summary>
    /// Bollinger Bands: middle SMA plus a band at ±k standard deviations, computed in O(N) time.
    /// </summary>
    /// <param name="source">Input points (sorted by X).</param>
    /// <param name="period">Window size (default 20).</param>
    /// <param name="k">Non-negative finite standard deviation multiplier (default 2).</param>
    public static BollingerBandsResult BollingerBands(IReadOnlyList<PointD> source, int period = 20, double k = 2.0)
    {
        ValidateInput(source, period);

        if (!ValidationHelper.IsFinite(k) || k < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(k), k, "Standard deviation multiplier k must be finite and non-negative.");
        }

        var count = Math.Max(0, source.Count - period + 1);
        var middle = new List<PointD>(count);
        var band = new List<BandPoint>(count);

        if (source.Count >= period)
        {
            // O(N) sliding window using shifted values (anchored to first finite value) to preserve numerical stability
            var anchor = 0.0;
            for (var i = 0; i < source.Count; i++)
            {
                if (ValidationHelper.IsFinite(source[i].Y))
                {
                    anchor = source[i].Y;
                    break;
                }
            }

            var sum = 0.0;
            var sumSq = 0.0;
            var invalidCount = 0;

            for (var i = 0; i < source.Count; i++)
            {
                var yIn = source[i].Y;
                if (ValidationHelper.IsFinite(yIn))
                {
                    var dIn = yIn - anchor;
                    sum += dIn;
                    sumSq += dIn * dIn;
                }
                else
                {
                    invalidCount++;
                }

                if (i >= period)
                {
                    var yOut = source[i - period].Y;
                    if (ValidationHelper.IsFinite(yOut))
                    {
                        var dOut = yOut - anchor;
                        sum -= dOut;
                        sumSq -= dOut * dOut;
                    }
                    else
                    {
                        invalidCount--;
                    }
                }

                if (i >= period - 1)
                {
                    if (invalidCount > 0 || !ValidationHelper.IsFinite(sumSq))
                    {
                        // Fallback exact window pass if overflowed or NaN present
                        ComputeExactWindow(source, i - period + 1, period, out var exactMean, out var exactSigma);
                        middle.Add(new PointD(source[i].X, exactMean));
                        band.Add(new BandPoint(source[i].X, exactMean - (k * exactSigma), exactMean + (k * exactSigma)));
                    }
                    else
                    {
                        var shiftedMean = sum / period;
                        var mean = anchor + shiftedMean;
                        var variance = (sumSq / period) - (shiftedMean * shiftedMean);
                        if (variance < 0)
                        {
                            variance = 0;
                        }

                        var sigma = Math.Sqrt(variance);
                        middle.Add(new PointD(source[i].X, mean));
                        band.Add(new BandPoint(source[i].X, mean - (k * sigma), mean + (k * sigma)));
                    }
                }
            }
        }

        return new BollingerBandsResult(
            new LineSeries(middle) { Title = $"BB {period} middle" },
            new BandSeries(band) { Title = $"BB {period} ±{k}σ" });
    }

    /// <summary>
    /// Bollinger Bands over an OHLC series' Close prices.
    /// </summary>
    public static BollingerBandsResult BollingerBands(OhlcSeries source, int period = 20, double k = 2.0)
    {
        return BollingerBands(ToClosePoints(source), period, k);
    }

    private static void ComputeExactWindow(IReadOnlyList<PointD> source, int start, int period, out double mean, out double sigma)
    {
        var sum = 0.0;
        for (var j = start; j < start + period; j++)
        {
            if (!ValidationHelper.IsFinite(source[j].Y))
            {
                mean = double.NaN;
                sigma = double.NaN;
                return;
            }

            sum += source[j].Y;
        }

        mean = sum / period;
        var variance = 0.0;
        for (var j = start; j < start + period; j++)
        {
            var d = source[j].Y - mean;
            variance += d * d;
        }

        sigma = Math.Sqrt(variance / period);
    }

    private static IReadOnlyList<PointD> ToClosePoints(OhlcSeries source)
    {
        if (source == null)
        {
            throw new ArgumentNullException(nameof(source));
        }

        lock (source.SyncRoot)
        {
            var points = new List<PointD>(source.Data.Count);
            for (var i = 0; i < source.Data.Count; i++)
            {
                points.Add(new PointD(source.Data[i].X, source.Data[i].Close));
            }

            return points;
        }
    }

    private static void ValidateInput(IReadOnlyList<PointD> source, int period)
    {
        if (source == null)
        {
            throw new ArgumentNullException(nameof(source));
        }

        if (period < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(period), period, "Period must be at least 1");
        }
    }
}
