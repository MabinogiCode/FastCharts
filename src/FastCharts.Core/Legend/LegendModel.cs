using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using FastCharts.Core.Series;

namespace FastCharts.Core.Legend;

/// <summary>
/// Legend of a chart: one item per series.
/// </summary>
public sealed class LegendModel
{
    /// <summary>
    /// Gets the legend entries.
    /// </summary>
    public ObservableCollection<LegendItem> Items { get; } = new();
    /// <summary>
    /// Gets or sets whether the legend is drawn.
    /// </summary>
    public bool IsVisible { get; set; } = true;

    /// <summary>
    /// Rebuilds the entries from the series (heatmaps are skipped: the color bar is their legend); untitled series are named "Series N".
    /// </summary>
    public void SyncFromSeries(IReadOnlyList<SeriesBase> seriesList)
    {
        Items.Clear();
        for (var i = 0; i < seriesList.Count; i++)
        {
            var s = seriesList[i];
            if (s is HeatmapSeries)
            {
                continue; // its colors are explained by the color bar, not by a legend swatch
            }

            var title = s.Title ?? $"Series {i + 1}";
            Items.Add(new LegendItem(title, s, i));
        }
    }

    /// <summary>
    /// Returns the entry of the given series, or <c>null</c> when there is none.
    /// </summary>
    public LegendItem? FindBySeries(SeriesBase s)
    {
        return Items.FirstOrDefault(it => ReferenceEquals(it.SeriesReference, s));
    }
}
