using FastCharts.Core;
using FastCharts.Core.Primitives;
using FastCharts.Rendering.Skia.Rendering;
using SkiaSharp;

namespace FastCharts.Rendering.Skia;

/// <summary>
/// Public rendering context passed to custom series and annotation renderers registered on <see cref="SkiaChartRenderer"/>.
/// </summary>
public sealed class SkiaRenderContext
{
    internal SkiaRenderContext(RenderContext inner)
    {
        Model = inner.Model;
        Canvas = inner.Canvas;
        PlotRect = inner.PlotRect;
        PixelWidth = inner.PixelWidth;
        PixelHeight = inner.PixelHeight;
        EffectiveXRange = inner.XRange;
        EffectiveYRange = inner.YRange;
        EffectiveSecondaryYRange = inner.SecondaryYRange;
    }

    /// <summary>
    /// Gets the chart model being rendered.
    /// </summary>
    public ChartModel Model { get; }

    /// <summary>
    /// Gets the target Skia canvas.
    /// </summary>
    public SKCanvas Canvas { get; }

    /// <summary>
    /// Gets the plot rectangle in surface coordinates.
    /// </summary>
    public SKRect PlotRect { get; }

    /// <summary>
    /// Gets the surface width.
    /// </summary>
    public int PixelWidth { get; }

    /// <summary>
    /// Gets the surface height.
    /// </summary>
    public int PixelHeight { get; }

    /// <summary>
    /// Gets the effective X visible range used for this frame.
    /// </summary>
    public FRange EffectiveXRange { get; }

    /// <summary>
    /// Gets the effective primary Y visible range used for this frame.
    /// </summary>
    public FRange EffectiveYRange { get; }

    /// <summary>
    /// Gets the effective secondary Y visible range used for this frame, if any.
    /// </summary>
    public FRange? EffectiveSecondaryYRange { get; }

    /// <summary>
    /// Maps a data X value to a pixel X coordinate using the current X axis transform.
    /// </summary>
    public float DataToPixelX(double dataX)
    {
        return PixelMapper.X(dataX, Model.XAxis, EffectiveXRange, PlotRect);
    }

    /// <summary>
    /// Maps a data Y value to a pixel Y coordinate using the primary (0) or secondary (1) Y axis transform.
    /// </summary>
    public float DataToPixelY(double dataY, int yAxisIndex = 0)
    {
        if (yAxisIndex == 1 && Model.YAxisSecondary != null && EffectiveSecondaryYRange.HasValue)
        {
            return PixelMapper.Y(dataY, Model.YAxisSecondary, EffectiveSecondaryYRange.Value, PlotRect);
        }

        return PixelMapper.Y(dataY, Model.YAxis, EffectiveYRange, PlotRect);
    }
}
