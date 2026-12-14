using System.Collections.Generic;
using FastCharts.Core;
using FastCharts.Core.Primitives;
using SkiaSharp;

namespace FastCharts.Rendering.Skia.Rendering;

internal sealed class RenderContext
{
    public ChartModel Model { get; }

    public SKCanvas Canvas { get; }

    public SKRect PlotRect { get; }

    public SkiaPaintPack Paints { get; }

    public int PixelWidth { get; }

    public int PixelHeight { get; }

    public FRange XRange { get; }

    public FRange YRange { get; }

    public FRange? SecondaryYRange { get; }

    public bool IsExport { get; }

    public IReadOnlyList<double> XMajorTicks { get; set; } = System.Array.Empty<double>();

    public IReadOnlyList<double> YMajorTicks { get; set; } = System.Array.Empty<double>();

    public IReadOnlyList<double> XMinorTicks { get; set; } = System.Array.Empty<double>();

    public IReadOnlyList<double> YMinorTicks { get; set; } = System.Array.Empty<double>();

    public IReadOnlyList<double>? Y2MajorTicks { get; set; }

    public IReadOnlyList<double>? Y2MinorTicks { get; set; }

    public RenderContext(
        ChartModel model,
        SKCanvas canvas,
        SKRect plotRect,
        SkiaPaintPack paints,
        int w,
        int h,
        FRange xRange,
        FRange yRange,
        FRange? secondaryYRange,
        bool isExport = false)
    {
        Model = model;
        Canvas = canvas;
        PlotRect = plotRect;
        Paints = paints;
        PixelWidth = w;
        PixelHeight = h;
        XRange = xRange;
        YRange = yRange;
        SecondaryYRange = secondaryYRange;
        IsExport = isExport;
    }
}
