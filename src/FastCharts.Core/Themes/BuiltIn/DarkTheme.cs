using System.Collections.Generic;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Primitives;

namespace FastCharts.Core.Themes.BuiltIn;

/// <summary>
/// Dark theme: near-black background with light axes and labels.
/// </summary>
public sealed class DarkTheme : ITheme
{
    /// <inheritdoc />
    public ColorRgba AxisColor => new(180, 180, 180);
    /// <inheritdoc />
    public ColorRgba GridColor => new(120, 120, 120, 40);
    /// <inheritdoc />
    public ColorRgba LabelColor => new(190, 190, 190);
    /// <inheritdoc />
    public double AxisThickness => 1;
    /// <inheritdoc />
    public double GridThickness => 1;
    /// <inheritdoc />
    public double TickLength => 5;
    /// <inheritdoc />
    public double LabelTextSize => 12;
    /// <inheritdoc />
    public ColorRgba PrimarySeriesColor => new(51, 153, 255);
    /// <inheritdoc />
    public IReadOnlyList<ColorRgba> SeriesPalette => Palette;

    private static readonly ColorRgba[] Palette = new ColorRgba[]
    {
        new( 51, 153, 255),
        new(255, 128,  64),
        new( 60, 220, 130),
        new(220,  70, 140),
        new(155, 120, 255),
        new(255, 200,  60),
    };

    /// <inheritdoc />
    public ColorRgba PlotBackgroundColor => new(18, 18, 18);
    /// <inheritdoc />
    public ColorRgba SurfaceBackgroundColor => new(18, 18, 18);
}
