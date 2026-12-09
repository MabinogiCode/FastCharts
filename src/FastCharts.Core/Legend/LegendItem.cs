namespace FastCharts.Core.Legend;

/// <summary>
/// One legend entry: the title, visibility and the series it stands for.
/// </summary>
public sealed class LegendItem
{
    /// <summary>
    /// Initializes a new, visible instance of the <see cref="LegendItem"/> class.
    /// </summary>
    public LegendItem(string title, object seriesRef, int index)
    {
        Title = title;
        SeriesReference = seriesRef;
        SeriesIndex = index;
        IsVisible = true;
    }
    /// <summary>
    /// Gets or sets the text shown for the entry.
    /// </summary>
    public string Title { get; set; }
    /// <summary>
    /// Gets the series this entry stands for.
    /// </summary>
    public object SeriesReference { get; }
    /// <summary>
    /// Gets the index of the series in the chart.
    /// </summary>
    public int SeriesIndex { get; }
    /// <summary>
    /// Gets or sets whether the series is visible.
    /// </summary>
    public bool IsVisible { get; set; }
}
