using ReactiveUI;

namespace FastCharts.Core.Interaction;

/// <summary>
/// Clickable legend area, in pixels, linked to the series it toggles.
/// </summary>
public sealed class LegendHit : ReactiveObject
{
    private double _x;
    private double _y;
    private double _width;
    private double _height;
    private object? _seriesReference;

    /// <summary>
    /// Gets or sets the left edge of the area.
    /// </summary>
    public double X
    {
        get => _x;
        set => this.RaiseAndSetIfChanged(ref _x, value);
    }

    /// <summary>
    /// Gets or sets the top edge of the area.
    /// </summary>
    public double Y
    {
        get => _y;
        set => this.RaiseAndSetIfChanged(ref _y, value);
    }

    /// <summary>
    /// Gets or sets the width of the area.
    /// </summary>
    public double Width
    {
        get => _width;
        set => this.RaiseAndSetIfChanged(ref _width, value);
    }

    /// <summary>
    /// Gets or sets the height of the area.
    /// </summary>
    public double Height
    {
        get => _height;
        set => this.RaiseAndSetIfChanged(ref _height, value);
    }

    /// <summary>
    /// Gets or sets the series this legend entry stands for.
    /// </summary>
    public object? SeriesReference
    {
        get => _seriesReference;
        set => this.RaiseAndSetIfChanged(ref _seriesReference, value);
    }
}