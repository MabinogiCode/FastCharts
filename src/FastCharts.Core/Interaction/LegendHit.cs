namespace FastCharts.Core.Interaction;

/// <summary>
/// Clickable legend area, in pixels, linked to the series it toggles.
/// Lightweight DTO without observable overhead (recreated during legend layout).
/// </summary>
public sealed class LegendHit
{
    /// <summary>
    /// Gets or sets the left edge of the area.
    /// </summary>
    public double X { get; set; }

    /// <summary>
    /// Gets or sets the top edge of the area.
    /// </summary>
    public double Y { get; set; }

    /// <summary>
    /// Gets or sets the width of the area.
    /// </summary>
    public double Width { get; set; }

    /// <summary>
    /// Gets or sets the height of the area.
    /// </summary>
    public double Height { get; set; }

    /// <summary>
    /// Gets or sets the series this legend entry stands for.
    /// </summary>
    public object? SeriesReference { get; set; }
}
