using FastCharts.Core.Colors;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using SkiaSharp;

namespace FastCharts.Rendering.Skia.Rendering.Layers;

/// <summary>
/// Draws heatmap series as one image of the grid, stretched over the grid extent without smoothing
/// (one flat-colored block per cell) and clipped to the plot.
/// </summary>
internal sealed class HeatmapLayer : ISeriesSubLayer
{
    public void Render(RenderContext ctx)
    {
        var model = ctx.Model;
        FitColorRange(model);

        foreach (var s in model.Series)
        {
            if (s is not HeatmapSeries hs || !hs.IsVisible)
            {
                continue;
            }

            var yAxis = (hs.YAxisIndex == 1 && model.YAxisSecondary != null) ? model.YAxisSecondary : model.YAxis;
            var left = PixelMapper.X(hs.XMin, model.XAxis, ctx.PlotRect);
            var right = PixelMapper.X(hs.XMax, model.XAxis, ctx.PlotRect);
            var top = PixelMapper.Y(hs.YMax, yAxis, ctx.PlotRect);
            var bottom = PixelMapper.Y(hs.YMin, yAxis, ctx.PlotRect);
            var dest = new SKRect(left, top, right, bottom);

            using var bitmap = BuildBitmap(hs, model.ColorAxis);
            using var image = SKImage.FromBitmap(bitmap);
            using var paint = new SKPaint { IsAntialias = false };
            ctx.Canvas.Save();
            ctx.Canvas.ClipRect(ctx.PlotRect);
            ctx.Canvas.DrawImage(image, new SKRect(0, 0, hs.Columns, hs.Rows), dest, new SKSamplingOptions(SKFilterMode.Nearest), paint);
            ctx.Canvas.Restore();
        }
    }

    private static void FitColorRange(FastCharts.Core.ChartModel model)
    {
        if (!model.ColorAxis.AutoRange)
        {
            return;
        }

        var min = double.PositiveInfinity;
        var max = double.NegativeInfinity;
        foreach (var s in model.Series)
        {
            if (s is HeatmapSeries hs && hs.IsVisible && hs.TryGetValueRange(out var r))
            {
                if (r.Min < min)
                {
                    min = r.Min;
                }

                if (r.Max > max)
                {
                    max = r.Max;
                }
            }
        }

        if (min <= max)
        {
            model.ColorAxis.FitTo(min, max);
        }
    }

    private static SKBitmap BuildBitmap(HeatmapSeries hs, ColorAxis colorAxis)
    {
        var bitmap = new SKBitmap(hs.Columns, hs.Rows, SKColorType.Rgba8888, SKAlphaType.Premul);
        var pixels = new SKColor[hs.Columns * hs.Rows];
        lock (hs.SyncRoot)
        {
            for (var r = 0; r < hs.Rows; r++)
            {
                // Row 0 is the lowest Y, i.e. the last bitmap row
                var bitmapRow = hs.Rows - 1 - r;
                for (var c = 0; c < hs.Columns; c++)
                {
                    var col = colorAxis.GetColor(hs.GetValue(r, c));
                    pixels[(bitmapRow * hs.Columns) + c] = new SKColor(col.R, col.G, col.B, col.A);
                }
            }
        }

        bitmap.Pixels = pixels;
        return bitmap;
    }
}
