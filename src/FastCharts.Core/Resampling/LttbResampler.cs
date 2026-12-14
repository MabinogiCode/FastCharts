using System;
using System.Collections.Generic;
using System.Diagnostics;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Helpers;
using FastCharts.Core.Primitives;

namespace FastCharts.Core.Resampling;

/// <summary>
/// LTTB (Largest Triangle Three Buckets) resampling algorithm implementation.
/// Optimized for preserving visual characteristics while reducing point count,
/// with NaN/Infinity resilience and numerically stable triangle area calculation.
/// </summary>
public sealed class LttbResampler : IResampler
{
    /// <inheritdoc />
    public string AlgorithmName => "LTTB (Largest Triangle Three Buckets)";

    /// <inheritdoc />
    public bool PreservesShape => true;

    /// <inheritdoc />
    public (int MinPoints, int MaxPoints) OptimalRange => (100, 10_000_000);

    /// <summary>
    /// Time taken for the last resampling operation in milliseconds.
    /// </summary>
    public double LastOperationTime { get; private set; }

    /// <summary>
    /// Resamples data using the LTTB algorithm with edge case handling.
    /// </summary>
    /// <param name="data">Source data points (must be sorted by X).</param>
    /// <param name="targetCount">Desired number of output points.</param>
    /// <returns>Resampled points preserving visual characteristics.</returns>
    public IReadOnlyList<PointD> Resample(IReadOnlyList<PointD> data, int targetCount)
    {
        var startTimestamp = Stopwatch.GetTimestamp();

        try
        {
            if (data == null || data.Count == 0 || targetCount <= 0)
            {
                return Array.Empty<PointD>();
            }

            if (data.Count <= targetCount)
            {
                return data;
            }

            if (data.Count <= 3 || targetCount <= 2)
            {
                return HandleTinyDataset(data, targetCount);
            }

            return PerformLttbResampling(data, targetCount);
        }
        finally
        {
            var elapsedTicks = Stopwatch.GetTimestamp() - startTimestamp;
            LastOperationTime = (elapsedTicks * 1000.0) / Stopwatch.Frequency;
        }
    }

    /// <summary>
    /// Gets resampling statistics from the last operation.
    /// </summary>
    public ResamplingStats GetLastStats(int originalCount, int resampledCount)
    {
        var reductionRatio = originalCount > 0 ? (double)resampledCount / originalCount : 1.0;
        return new ResamplingStats(originalCount, resampledCount, reductionRatio, LastOperationTime);
    }

    private static IReadOnlyList<PointD> HandleTinyDataset(IReadOnlyList<PointD> data, int targetCount)
    {
        if (targetCount <= 0)
        {
            return Array.Empty<PointD>();
        }

        if (targetCount == 1)
        {
            return new[] { data[data.Count / 2] };
        }

        if (targetCount == 2)
        {
            return new[] { data[0], data[data.Count - 1] };
        }

        if (data.Count <= targetCount)
        {
            return data;
        }

        var result = new List<PointD>(targetCount) { data[0] };
        for (var i = 1; i < targetCount - 1; i++)
        {
            var index = (int)Math.Round(i * (data.Count - 1.0) / (targetCount - 1.0));
            if (index >= data.Count)
            {
                index = data.Count - 1;
            }

            result.Add(data[index]);
        }

        result.Add(data[data.Count - 1]);
        return result;
    }

    private static IReadOnlyList<PointD> PerformLttbResampling(IReadOnlyList<PointD> data, int targetCount)
    {
        var result = new List<PointD>(targetCount) { data[0] };
        var bucketSize = (double)(data.Count - 2) / (targetCount - 2);
        var lastValidPrev = IsFinitePoint(data[0]) ? data[0] : new PointD(0, 0);

        for (var i = 1; i < targetCount - 1; i++)
        {
            var bucketStart = (int)Math.Floor(bucketSize * (i - 1)) + 1;
            var bucketEnd = (int)Math.Floor(bucketSize * i) + 1;
            if (bucketEnd > data.Count - 1)
            {
                bucketEnd = data.Count - 1;
            }

            var prevPoint = result[result.Count - 1];
            if (IsFinitePoint(prevPoint))
            {
                lastValidPrev = prevPoint;
            }
            else
            {
                prevPoint = lastValidPrev;
            }

            var nextBucketStart = (int)Math.Floor(bucketSize * i) + 1;
            var nextBucketEnd = (int)Math.Floor(bucketSize * (i + 1)) + 1;
            if (nextBucketEnd > data.Count)
            {
                nextBucketEnd = data.Count;
            }

            // Compute shifted average of finite points in next bucket to avoid overflow
            var avgX = 0.0;
            var avgY = 0.0;
            var count = 0;
            for (var j = nextBucketStart; j < nextBucketEnd; j++)
            {
                var p = data[j];
                if (!IsFinitePoint(p))
                {
                    continue;
                }

                count++;
                avgX += (p.X - avgX) / count;
                avgY += (p.Y - avgY) / count;
            }

            if (count == 0)
            {
                var lastPt = data[data.Count - 1];
                if (IsFinitePoint(lastPt))
                {
                    avgX = lastPt.X;
                    avgY = lastPt.Y;
                }
                else
                {
                    avgX = prevPoint.X;
                    avgY = prevPoint.Y;
                }
            }

            var maxArea = -1.0;
            var selectedIndex = bucketStart;
            var foundFinite = false;

            for (var j = bucketStart; j < bucketEnd; j++)
            {
                var p = data[j];
                if (!IsFinitePoint(p))
                {
                    continue;
                }

                var area = CalculateTriangleArea(prevPoint.X, prevPoint.Y, p.X, p.Y, avgX, avgY);
                if (!foundFinite || area > maxArea)
                {
                    maxArea = area;
                    selectedIndex = j;
                    foundFinite = true;
                }
            }

            result.Add(data[selectedIndex]);
        }

        result.Add(data[data.Count - 1]);
        return result;
    }

    private static bool IsFinitePoint(PointD p)
    {
        return ValidationHelper.IsFinite(p.X) && ValidationHelper.IsFinite(p.Y);
    }

    private static double CalculateTriangleArea(double x1, double y1, double x2, double y2, double x3, double y3)
    {
        // Shifted cross-product avoids catastrophic cancellation on large-offset X (e.g. OADates / timestamps)
        var area = Math.Abs(((x1 - x3) * (y2 - y1)) - ((x1 - x2) * (y3 - y1)));
        return double.IsNaN(area) ? 0.0 : area;
    }
}
