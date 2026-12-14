using System;
using System.Collections.Generic;
using FastCharts.Core;
using FastCharts.Core.Interaction;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;

namespace FastCharts.Rendering.Skia.Helpers;

/// <summary>
/// Single source of truth for resolving series colors across rendering layers, legend and tooltips.
/// </summary>
internal static class SeriesColorResolver
{
    public static ColorRgba ResolveSeriesColor(ChartModel model, object? seriesRef, IReadOnlyList<ColorRgba>? palette)
    {
        var primary = model.Theme.PrimarySeriesColor;
        if (palette == null || palette.Count == 0)
        {
            return primary;
        }

        if (seriesRef is TooltipSeriesValue tooltipValue)
        {
            if (tooltipValue.SeriesReference != null)
            {
                seriesRef = tooltipValue.SeriesReference;
            }
            else if (tooltipValue.PaletteIndex.HasValue && tooltipValue.PaletteIndex.Value >= 0)
            {
                return palette[tooltipValue.PaletteIndex.Value % palette.Count];
            }
            else
            {
                return primary;
            }
        }

        if (seriesRef is not SeriesBase series)
        {
            return primary;
        }

        if (series.Color.HasValue)
        {
            return series.Color.Value;
        }

        var idx = series.PaletteIndex ?? IndexAmongKind(model, series);
        return idx >= 0 ? palette[idx % palette.Count] : primary;
    }

    private static int IndexAmongKind(ChartModel model, SeriesBase series)
    {
        var group = ColorGroup(series);
        var count = 0;
        var seriesList = model.Series;

        for (var i = 0; i < seriesList.Count; i++)
        {
            var candidate = seriesList[i];
            if (ReferenceEquals(candidate, series))
            {
                return count;
            }

            if (ColorGroup(candidate) == group)
            {
                count++;
            }
        }

        return -1;
    }

    private static Type ColorGroup(SeriesBase series)
    {
        return series switch
        {
            AreaSeries => typeof(AreaSeries),
            StepLineSeries => typeof(StepLineSeries),
            LineSeries => typeof(LineSeries),
            ScatterSeries => typeof(ScatterSeries),
            BarSeries => typeof(BarSeries),
            _ => series.GetType()
        };
    }
}
