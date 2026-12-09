using ReactiveUI;

namespace FastCharts.Core.Interaction;

/// <summary>
/// Value of one series at the tooltip position.
/// </summary>
public sealed class TooltipSeriesValue : ReactiveObject
{
    private string? _title;
    private double _x;
    private double _y;
    private int? _paletteIndex;

    /// <summary>
    /// Gets or sets the series title.
    /// </summary>
    public string? Title
    {
        get => _title;
        set => this.RaiseAndSetIfChanged(ref _title, value);
    }

    /// <summary>
    /// Gets or sets the X value.
    /// </summary>
    public double X
    {
        get => _x;
        set => this.RaiseAndSetIfChanged(ref _x, value);
    }

    /// <summary>
    /// Gets or sets the Y value.
    /// </summary>
    public double Y
    {
        get => _y;
        set => this.RaiseAndSetIfChanged(ref _y, value);
    }

    /// <summary>
    /// Gets or sets the palette index of the series color, or <c>null</c> when it has an explicit color.
    /// </summary>
    public int? PaletteIndex
    {
        get => _paletteIndex;
        set => this.RaiseAndSetIfChanged(ref _paletteIndex, value);
    }
}