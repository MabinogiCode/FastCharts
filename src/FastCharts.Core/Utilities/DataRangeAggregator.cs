using System;
using System.Collections.Generic;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Annotations;
using FastCharts.Core.Helpers;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;

namespace FastCharts.Core.Utilities;

/// <summary>
/// Aggregates finite data ranges across a collection of series implementing <see cref="ISeriesRangeProvider"/>
/// and optional annotations marked with <see cref="IAnnotation.IncludeInAutoFit"/>.
/// </summary>
internal static class DataRangeAggregator
{
    public static DataRangeAggregatorResult Aggregate(IEnumerable<SeriesBase> series, IEnumerable<IAnnotation>? annotations = null)
    {
        if (series == null)
        {
            throw new ArgumentNullException(nameof(series));
        }

        var hasX = false;
        double xMin = 0, xMax = 0;
        var hasPrimary = false;
        double pyMin = 0, pyMax = 0;
        var hasSecondary = false;
        double syMin = 0, syMax = 0;

        foreach (var s in series)
        {
            if (s == null || !s.IsVisible)
            {
                continue;
            }

            FRange xr = default;
            FRange yr = default;
            bool hasRanges;
            lock (s.SyncRoot)
            {
                if (s.IsEmpty)
                {
                    continue;
                }

                hasRanges = s is ISeriesRangeProvider rp && rp.TryGetRanges(out xr, out yr);
            }

            if (!hasRanges)
            {
                continue;
            }

            if (ValidationHelper.IsFinite(xr.Min) && ValidationHelper.IsFinite(xr.Max))
            {
                Expand(ref hasX, ref xMin, ref xMax, xr.Min, xr.Max);
            }

            if (ValidationHelper.IsFinite(yr.Min) && ValidationHelper.IsFinite(yr.Max))
            {
                if (s.YAxisIndex == 1)
                {
                    Expand(ref hasSecondary, ref syMin, ref syMax, yr.Min, yr.Max);
                }
                else
                {
                    Expand(ref hasPrimary, ref pyMin, ref pyMax, yr.Min, yr.Max);
                }
            }
        }

        if (annotations != null)
        {
            foreach (var annotation in annotations)
            {
                if (annotation == null || !annotation.IsVisible || !annotation.IncludeInAutoFit)
                {
                    continue;
                }

                if (annotation is AnnotationLine line && ValidationHelper.IsFinite(line.Value))
                {
                    if (line.Orientation == AnnotationOrientation.Horizontal)
                    {
                        Expand(ref hasPrimary, ref pyMin, ref pyMax, line.Value, line.Value);
                    }
                    else
                    {
                        Expand(ref hasX, ref xMin, ref xMax, line.Value, line.Value);
                    }
                }
                else if (annotation is AnnotationRange range &&
                         ValidationHelper.IsFinite(range.StartValue) &&
                         ValidationHelper.IsFinite(range.EndValue))
                {
                    if (range.Orientation == AnnotationOrientation.Horizontal)
                    {
                        Expand(ref hasPrimary, ref pyMin, ref pyMax, range.StartValue, range.EndValue);
                    }
                    else
                    {
                        Expand(ref hasX, ref xMin, ref xMax, range.StartValue, range.EndValue);
                    }
                }
            }
        }

        return new DataRangeAggregatorResult(hasX, hasPrimary, hasSecondary, xMin, xMax, pyMin, pyMax, syMin, syMax);
    }

    private static void Expand(ref bool has, ref double min, ref double max, double candMin, double candMax)
    {
        var lo = Math.Min(candMin, candMax);
        var hi = Math.Max(candMin, candMax);
        if (!has)
        {
            has = true;
            min = lo;
            max = hi;
        }
        else
        {
            if (lo < min)
            {
                min = lo;
            }

            if (hi > max)
            {
                max = hi;
            }
        }
    }
}
