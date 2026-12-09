using FastCharts.Core.Abstractions;
using FastCharts.Core.Axes;
using FastCharts.Core.Colors;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using FastCharts.Core.Utilities;
using System.Runtime.CompilerServices;
using SkiaSharp;

namespace FastCharts.Rendering.Skia.Rendering.Layers;

/// <summary>
/// Draws heatmap series as one image of the grid, stretched over the grid extent without smoothing
/// (one flat-colored block per cell) and clipped to the plot.
/// </summary>
internal sealed class HeatmapLayer : ISeriesSubLayer
{
    // One cached grid image per series, rebuilt only when the values or the coloring change
    private readonly ConditionalWeakTable<HeatmapSeries, HeatmapImageCacheEntry> _cache = new();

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

            ctx.Canvas.Save();
            ctx.Canvas.ClipRect(ctx.PlotRect);
            if (AxisCoordinates.IsLogarithmic(model.XAxis, out _) || AxisCoordinates.IsLogarithmic(yAxis, out _))
            {
                // Cells are uniform in data space, not in pixels: place each one through the axes
                DrawCells(ctx, hs, yAxis);
            }
            else
            {
                var image = GetImage(hs, model.ColorAxis);
                using var paint = new SKPaint { IsAntialias = false };
                ctx.Canvas.DrawImage(image, new SKRect(0, 0, hs.Columns, hs.Rows), dest, new SKSamplingOptions(SKFilterMode.Nearest), paint);
            }

            ctx.Canvas.Restore();
        }
    }

    private static void DrawCells(RenderContext ctx, HeatmapSeries hs, IAxis<double> yAxis)
    {
        var model = ctx.Model;
        var dx = (hs.XMax - hs.XMin) / hs.Columns;
        var dy = (hs.YMax - hs.YMin) / hs.Rows;
        using var paint = new SKPaint { IsAntialias = false, Style = SKPaintStyle.Fill };
        lock (hs.SyncRoot)
        {
            for (var r = 0; r < hs.Rows; r++)
            {
                var top = PixelMapper.Y(hs.YMin + ((r + 1) * dy), yAxis, ctx.PlotRect);
                var bottom = PixelMapper.Y(hs.YMin + (r * dy), yAxis, ctx.PlotRect);
                for (var c = 0; c < hs.Columns; c++)
                {
                    var col = model.ColorAxis.GetColor(hs.GetValue(r, c));
                    if (col.A == 0)
                    {
                        continue;
                    }

                    var left = PixelMapper.X(hs.XMin + (c * dx), model.XAxis, ctx.PlotRect);
                    var right = PixelMapper.X(hs.XMin + ((c + 1) * dx), model.XAxis, ctx.PlotRect);
                    paint.Color = new SKColor(col.R, col.G, col.B, col.A);
                    ctx.Canvas.DrawRect(new SKRect(left, top, right, bottom), paint);
                }
            }
        }
    }

    private SKImage GetImage(HeatmapSeries hs, ColorAxis colorAxis)
    {
        var entry = _cache.GetOrCreateValue(hs);
        var range = colorAxis.Range;
        if (entry.Image == null ||
            entry.DataVersion != hs.DataVersion ||
            !ReferenceEquals(entry.Gradient, colorAxis.Gradient) ||
            !DoubleUtils.AreEqual(entry.RangeMin, range.Min) ||
            !DoubleUtils.AreEqual(entry.RangeMax, range.Max) ||
            entry.NoData.R != colorAxis.NoDataColor.R || entry.NoData.G != colorAxis.NoDataColor.G ||
            entry.NoData.B != colorAxis.NoDataColor.B || entry.NoData.A != colorAxis.NoDataColor.A)
        {
            using var bitmap = BuildBitmap(hs, colorAxis);
            entry.Image?.Dispose();
            entry.Image = SKImage.FromBitmap(bitmap);
            entry.DataVersion = hs.DataVersion;
            entry.Gradient = colorAxis.Gradient;
            entry.RangeMin = range.Min;
            entry.RangeMax = range.Max;
            entry.NoData = colorAxis.NoDataColor;
        }

        return entry.Image!;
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
