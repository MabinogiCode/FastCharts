using System.Collections.Generic;
using FastCharts.Core.Legend;
using FastCharts.Core.Series;

namespace FastCharts.Core.Services;

/// <summary>
/// Default implementation of legend synchronization service.
/// </summary>
public sealed class LegendSyncService : ILegendSyncService
{
    /// <inheritdoc />
    public void SyncLegendWithSeries(LegendModel? legend, IEnumerable<SeriesBase>? series)
    {
        if (legend == null || series == null)
        {
            return;
        }

        var seriesList = series as IReadOnlyList<SeriesBase> ?? new List<SeriesBase>(series);
        legend.SyncFromSeries(seriesList);
    }

    /// <inheritdoc />
    public void UpdateSeriesVisibility(LegendModel? legend, SeriesBase? series, bool isVisible)
    {
        if (legend == null || series == null)
        {
            return;
        }

        series.IsVisible = isVisible;

        var legendItem = legend.FindBySeries(series);
        if (legendItem != null)
        {
            legendItem.IsVisible = isVisible;
        }
    }
}
