using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using FastCharts.Core;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Axes;
using FastCharts.Core.Colors;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using FastCharts.Core.Utilities;
using SkiaSharp;

namespace FastCharts.Rendering.Skia.Rendering.Layers;

/// <summary>
/// Draws heatmap series as a cached grid image (linear axes) or viewport-culled cells (non-linear axes).
/// Deterministically disposes cached native images when series are removed or renderer is disposed.
/// </summary>
internal sealed class HeatmapLayer : ISeriesSubLayer, IDisposable
{
    private readonly Dictionary<HeatmapSeries, HeatmapImageCacheEntry> _cache = new();
    private readonly List<HeatmapSeries> _sweepList = new();

    public void Render(RenderContext ctx)
    {
        var model = ctx.Model;
        FitColorRange(model);

        for (var i = 0; i < model.Series.Count; i++)
        {
            if (model.Series[i] is HeatmapSeries hs)
            {
                RenderSingle(ctx, hs, fitRange: false);
            }
        }

        SweepUnseen();
    }

    public void RenderSingle(RenderContext ctx, HeatmapSeries hs, bool fitRange = true)
    {
        if (!hs.IsVisible)
        {
            return;
        }

        var model = ctx.Model;
        if (fitRange)
        {
            FitColorRange(model);
        }

        var useSecondary = hs.YAxisIndex == 1 && model.YAxisSecondary != null && ctx.SecondaryYRange.HasValue;
        var yAxis = useSecondary ? model.YAxisSecondary! : model.YAxis;
        var xr = ctx.XRange;
        var yr = useSecondary ? ctx.SecondaryYRange!.Value : ctx.YRange;

        var left = PixelMapper.X(hs.XMin, model.XAxis, xr, ctx.PlotRect);
        var right = PixelMapper.X(hs.XMax, model.XAxis, xr, ctx.PlotRect);
        var top = PixelMapper.Y(hs.YMax, yAxis, yr, ctx.PlotRect);
        var bottom = PixelMapper.Y(hs.YMin, yAxis, yr, ctx.PlotRect);

        ctx.Canvas.Save();
        ctx.Canvas.ClipRect(ctx.PlotRect);
        if (!AxisCoordinates.IsLinear(model.XAxis) || !AxisCoordinates.IsLinear(yAxis))
        {
            DrawCells(ctx, hs, yAxis, xr, yr);
        }
        else
        {
            var image = GetImage(hs, model.ColorAxis);
            using var paint = new SKPaint { IsAntialias = false };
            var flipX = left > right;
            var flipY = top > bottom;
            var normDest = new SKRect(Math.Min(left, right), Math.Min(top, bottom), Math.Max(left, right), Math.Max(top, bottom));
            if (flipX || flipY)
            {
                ctx.Canvas.Scale(flipX ? -1f : 1f, flipY ? -1f : 1f, normDest.MidX, normDest.MidY);
            }

            ctx.Canvas.DrawImage(image, new SKRect(0, 0, hs.Columns, hs.Rows), normDest, new SKSamplingOptions(SKFilterMode.Nearest), paint);
        }

        ctx.Canvas.Restore();
    }

    public void SweepUnseen()
    {
        _sweepList.Clear();
        foreach (var pair in _cache)
        {
            if (!pair.Value.Seen)
            {
                _sweepList.Add(pair.Key);
            }
            else
            {
                pair.Value.Seen = false;
            }
        }

        for (var i = 0; i < _sweepList.Count; i++)
        {
            _cache[_sweepList[i]].Dispose();
            _cache.Remove(_sweepList[i]);
        }
    }

    public void ClearCache()
    {
        foreach (var entry in _cache.Values)
        {
            entry.Dispose();
        }

        _cache.Clear();
        _sweepList.Clear();
    }

    public void Dispose()
    {
        ClearCache();
    }

    private static void DrawCells(RenderContext ctx, HeatmapSeries hs, IAxis<double> yAxis, FRange xr, FRange yr)
    {
        var model = ctx.Model;
        var dx = (hs.XMax - hs.XMin) / hs.Columns;
        var dy = (hs.YMax - hs.YMin) / hs.Rows;

        // Viewport culling: only iterate rows/columns intersecting the visible ranges
        var cStart = Math.Max(0, (int)Math.Floor((xr.Min - hs.XMin) / dx));
        var cEnd = Math.Min(hs.Columns, (int)Math.Ceiling((xr.Max - hs.XMin) / dx));
        var rStart = Math.Max(0, (int)Math.Floor((yr.Min - hs.YMin) / dy));
        var rEnd = Math.Min(hs.Rows, (int)Math.Ceiling((yr.Max - hs.YMin) / dy));
        if (cStart >= cEnd || rStart >= rEnd)
        {
            return;
        }

        using var paint = new SKPaint { IsAntialias = false, Style = SKPaintStyle.Fill };
        lock (hs.SyncRoot)
        {
            for (var r = rStart; r < rEnd; r++)
            {
                var top = PixelMapper.Y(hs.YMin + ((r + 1) * dy), yAxis, yr, ctx.PlotRect);
                var bottom = PixelMapper.Y(hs.YMin + (r * dy), yAxis, yr, ctx.PlotRect);
                if (!PixelMapper.IsFinite(top) || !PixelMapper.IsFinite(bottom))
                {
                    continue;
                }

                for (var c = cStart; c < cEnd; c++)
                {
                    var col = model.ColorAxis.GetColor(hs.GetValue(r, c));
                    if (col.A == 0)
                    {
                        continue;
                    }

                    var left = PixelMapper.X(hs.XMin + (c * dx), model.XAxis, xr, ctx.PlotRect);
                    var right = PixelMapper.X(hs.XMin + ((c + 1) * dx), model.XAxis, xr, ctx.PlotRect);
                    if (!PixelMapper.IsFinite(left) || !PixelMapper.IsFinite(right))
                    {
                        continue;
                    }

                    paint.Color = new SKColor(col.R, col.G, col.B, col.A);
                    ctx.Canvas.DrawRect(new SKRect(left, top, right, bottom), paint);
                }
            }
        }
    }

    private SKImage GetImage(HeatmapSeries hs, ColorAxis colorAxis)
    {
        if (!_cache.TryGetValue(hs, out var entry))
        {
            entry = new HeatmapImageCacheEntry();
            _cache[hs] = entry;
        }

        entry.Seen = true;
        var range = colorAxis.Range;
        if (entry.Image == null ||
            entry.DataVersion != hs.DataVersion ||
            !ReferenceEquals(entry.Gradient, colorAxis.Gradient) ||
            !DoubleUtils.AreExact(entry.RangeMin, range.Min) ||
            !DoubleUtils.AreExact(entry.RangeMax, range.Max) ||
            entry.NoData != colorAxis.NoDataColor)
        {
            using var bitmap = BuildBitmap(hs, colorAxis, out var capturedVersion);
            entry.Image?.Dispose();
            entry.Image = SKImage.FromBitmap(bitmap);
            entry.DataVersion = capturedVersion;
            entry.Gradient = colorAxis.Gradient;
            entry.RangeMin = range.Min;
            entry.RangeMax = range.Max;
            entry.NoData = colorAxis.NoDataColor;
        }

        return entry.Image!;
    }

    private static void FitColorRange(ChartModel model)
    {
        if (!model.ColorAxis.AutoRange)
        {
            return;
        }

        var min = double.PositiveInfinity;
        var max = double.NegativeInfinity;
        for (var i = 0; i < model.Series.Count; i++)
        {
            if (model.Series[i] is HeatmapSeries hs && hs.IsVisible && hs.TryGetValueRange(out var r))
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

    private static SKBitmap BuildBitmap(HeatmapSeries hs, ColorAxis colorAxis, out int capturedVersion)
    {
        var info = new SKImageInfo(hs.Columns, hs.Rows, SKColorType.Bgra8888, SKAlphaType.Premul);
        var bitmap = new SKBitmap(info);
        var rowPixels = new int[hs.Columns];
        var basePtr = bitmap.GetPixels();
        var rowBytes = bitmap.RowBytes;
        lock (hs.SyncRoot)
        {
            capturedVersion = hs.DataVersion;
            for (var r = 0; r < hs.Rows; r++)
            {
                var bitmapRow = hs.Rows - 1 - r;
                for (var c = 0; c < hs.Columns; c++)
                {
                    var col = colorAxis.GetColor(hs.GetValue(r, c));
                    if (col.A == 255)
                    {
                        rowPixels[c] = (255 << 24) | (col.R << 16) | (col.G << 8) | col.B;
                    }
                    else if (col.A == 0)
                    {
                        rowPixels[c] = 0;
                    }
                    else
                    {
                        var a = col.A;
                        var pr = ((col.R * a) + 127) / 255;
                        var pg = ((col.G * a) + 127) / 255;
                        var pb = ((col.B * a) + 127) / 255;
                        rowPixels[c] = (a << 24) | (pr << 16) | (pg << 8) | pb;
                    }
                }

                Marshal.Copy(rowPixels, 0, IntPtr.Add(basePtr, bitmapRow * rowBytes), hs.Columns);
            }
        }

        return bitmap;
    }
}
