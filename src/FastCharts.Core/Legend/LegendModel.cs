using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using FastCharts.Core.Series;

namespace FastCharts.Core.Legend;

/// <summary>
/// Legend of a chart: one item per series.
/// </summary>
public sealed class LegendModel
{
    private bool _isVisible = true;

    /// <summary>
    /// Raised when legend configuration (such as <see cref="IsVisible"/>) changes.
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>
    /// Gets the legend entries.
    /// </summary>
    public ObservableCollection<LegendItem> Items { get; } = new();

    /// <summary>
    /// Gets or sets whether the legend is drawn.
    /// </summary>
    public bool IsVisible
    {
        get => _isVisible;
        set
        {
            if (_isVisible == value)
            {
                return;
            }

            _isVisible = value;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Rebuilds the entries from the series (heatmaps are skipped: the color bar is their legend);
    /// preserves each series' visibility and names untitled series "Series N".
    /// </summary>
    public void SyncFromSeries(IReadOnlyList<SeriesBase> seriesList)
    {
        Items.Clear();
        for (var i = 0; i < seriesList.Count; i++)
        {
            var s = seriesList[i];
            if (s is HeatmapSeries)
            {
                continue;
            }

            var title = s.Title ?? $"Series {i + 1}";
            Items.Add(new LegendItem(title, s, i) { IsVisible = s.IsVisible });
        }
    }

    /// <summary>
    /// Returns the entry of the given series, or <c>null</c> when there is none.
    /// </summary>
    public LegendItem? FindBySeries(SeriesBase s)
    {
        for (var i = 0; i < Items.Count; i++)
        {
            if (ReferenceEquals(Items[i].SeriesReference, s))
            {
                return Items[i];
            }
        }

        return null;
    }
}
