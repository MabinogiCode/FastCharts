using FastCharts.Core.Series;

namespace FastCharts.Core.Interaction;

/// <summary>
/// Value of one series at the tooltip position.
/// Lightweight DTO without observable overhead (recreated on pointer movement).
/// </summary>
public sealed class TooltipSeriesValue
{
    /// <summary>
    /// Gets or sets the series title.
    /// </summary>
    public string? Title { get; set; }

    /// <summary>
    /// Gets or sets the X value.
    /// </summary>
    public double X { get; set; }

    /// <summary>
    /// Gets or sets the Y value.
    /// </summary>
    public double Y { get; set; }

    /// <summary>
    /// Gets or sets the palette index of the series color, or <c>null</c> when resolved automatically.
    /// </summary>
    public int? PaletteIndex { get; set; }

    /// <summary>
    /// Gets or sets the originating series reference so renderers can resolve the exact swatch color.
    /// </summary>
    public SeriesBase? SeriesReference { get; set; }
}
