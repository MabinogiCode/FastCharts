using System.Collections.Generic;
using FastCharts.Core.Legend;
using FastCharts.Core.Series;

namespace FastCharts.Core.Services;

/// <summary>
/// Service interface for synchronizing legend with series collection.
/// </summary>
public interface ILegendSyncService
{
    /// <summary>
    /// Synchronizes the legend model with the current series collection.
    /// </summary>
    void SyncLegendWithSeries(LegendModel? legend, IEnumerable<SeriesBase>? series);

    /// <summary>
    /// Updates legend item visibility for the specified series.
    /// </summary>
    void UpdateSeriesVisibility(LegendModel? legend, SeriesBase? series, bool isVisible);
}
