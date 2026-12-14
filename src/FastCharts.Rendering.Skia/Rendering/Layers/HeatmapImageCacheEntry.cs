using System;
using FastCharts.Core.Colors;
using FastCharts.Core.Primitives;
using SkiaSharp;

namespace FastCharts.Rendering.Skia.Rendering.Layers;

/// <summary>
/// Cached grid image of a heatmap with the inputs it was built from.
/// </summary>
internal sealed class HeatmapImageCacheEntry : IDisposable
{
    public SKImage? Image { get; set; }

    public int DataVersion { get; set; } = -1;

    public ColorGradient? Gradient { get; set; }

    public double RangeMin { get; set; }

    public double RangeMax { get; set; }

    public ColorRgba NoData { get; set; }

    public bool Seen { get; set; }

    public void Dispose()
    {
        Image?.Dispose();
        Image = null;
    }
}
