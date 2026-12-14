using System;
using System.Runtime.InteropServices;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Axes;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using FastCharts.Rendering.Skia.Helpers;
using SkiaSharp;

namespace FastCharts.Rendering.Skia.Rendering.Layers;

internal sealed class ScatterLayer : ISeriesSubLayer, IDisposable
{
    private const int RasterPointThreshold = 4096;
    private const long MaxRasterPixels = 16_000_000L;

    private int[]? _rasterPixels;
    private SKBitmap? _rasterBitmap;
    private int _rasterWidth;
    private int _rasterHeight;

    public void Render(RenderContext ctx)
    {
        for (var i = 0; i < ctx.Model.Series.Count; i++)
        {
            if (ctx.Model.Series[i] is ScatterSeries ss)
            {
                RenderSingle(ctx, ss);
            }
        }
    }

    public void ClearCache()
    {
        ReleaseRasterBuffer();
    }

    public void Dispose()
    {
        ReleaseRasterBuffer();
    }

    public void RenderSingle(RenderContext ctx, ScatterSeries ss)
    {
        if (ss.IsEmpty || !ss.IsVisible)
        {
            return;
        }

        var model = ctx.Model;
        var pr = ctx.PlotRect;
        var useSecondary = ss.YAxisIndex == 1 && model.YAxisSecondary != null && ctx.SecondaryYRange.HasValue;
        var yAxis = useSecondary ? model.YAxisSecondary! : model.YAxis;
        var xr = ctx.XRange;
        var yr = useSecondary ? ctx.SecondaryYRange!.Value : ctx.YRange;

        lock (ss.SyncRoot)
        {
            if (ss.IsEmpty)
            {
                return;
            }

            var c = SeriesColorResolver.ResolveSeriesColor(model, ss, model.Theme.SeriesPalette);
            if (ss is FastCharts.Core.DataBinding.Series.ObservableScatterSeries obsScatter)
            {
                var alpha = (byte)(RenderMath.Clamp01(obsScatter.MarkerOpacity) * c.A);
                c = new ColorRgba(c.R, c.G, c.B, alpha);
            }
            var size = (float)ss.MarkerSize;
            if (size < 1f)
            {
                size = 1f;
            }

            var plotW = (int)Math.Ceiling(pr.Width);
            var plotH = (int)Math.Ceiling(pr.Height);
            var usePixelRaster = c.A == 255
                && ss.Data.Count > RasterPointThreshold
                && size <= 6f
                && ss.MarkerShape is MarkerShape.Circle or MarkerShape.Square
                && plotW > 0
                && plotH > 0
                && ((long)plotW * plotH) <= MaxRasterPixels;

            ctx.Canvas.Save();
            ctx.Canvas.ClipRect(pr);

            if (usePixelRaster)
            {
                RenderPixelRaster(ctx, ss, yAxis, xr, yr, pr, plotW, plotH, size, c);
            }
            else
            {
                RenderVector(ctx, ss, yAxis, xr, yr, pr, size, c);
            }

            ctx.Canvas.Restore();
        }
    }

    private void RenderPixelRaster(
        RenderContext ctx,
        ScatterSeries ss,
        IAxis<double> yAxis,
        FRange xr,
        FRange yr,
        SKRect pr,
        int plotW,
        int plotH,
        float size,
        ColorRgba c)
    {
        EnsureRasterBuffer(plotW, plotH);
        var pixels = _rasterPixels!;
        Array.Clear(pixels, 0, plotW * plotH);

        var bgra = (c.A << 24) | (c.R << 16) | (c.G << 8) | c.B;
        var radius = (int)Math.Floor(size * 0.5f);
        var isCircle = ss.MarkerShape == MarkerShape.Circle;
        var rSq = (radius * radius) + radius;

        var xAxis = ctx.Model.XAxis;
        var xSpan = xr.Max - xr.Min;
        var ySpan = yr.Max - yr.Min;
        var canUseFastLinear = AxisCoordinates.IsLinear(xAxis) && AxisCoordinates.IsLinear(yAxis)
            && !double.IsInfinity(xSpan) && xSpan > 0
            && !double.IsInfinity(ySpan) && ySpan > 0;
        var xInverted = AxisCoordinates.IsInverted(xAxis);
        var yInverted = AxisCoordinates.IsInverted(yAxis);
        var invXSpan = canUseFastLinear ? (double)pr.Width / xSpan : 0.0;
        var invYSpan = canUseFastLinear ? (double)pr.Height / ySpan : 0.0;
        var prLeft = pr.Left;
        var prTop = pr.Top;
        var prWidth = pr.Width;
        var prHeight = pr.Height;
        var data = ss.Data;

        for (var i = 0; i < data.Count; i++)
        {
            var p = data[i];
            int cellX;
            int cellY;

            if (canUseFastLinear)
            {
                if (double.IsNaN(p.X) || double.IsNaN(p.Y) || p.X < xr.Min || p.X > xr.Max || p.Y < yr.Min || p.Y > yr.Max)
                {
                    continue;
                }

                var xOff = (p.X - xr.Min) * invXSpan;
                var yOff = (p.Y - yr.Min) * invYSpan;
                cellX = xInverted ? (int)(prWidth - xOff) : (int)xOff;
                cellY = yInverted ? (int)yOff : (int)(prHeight - yOff);
                if (cellX == plotW)
                {
                    cellX = plotW - 1;
                }

                if (cellY == plotH)
                {
                    cellY = plotH - 1;
                }
            }
            else
            {
                var px = PixelMapper.X(p.X, xAxis, xr, pr);
                var py = PixelMapper.Y(p.Y, yAxis, yr, pr);
                if (!PixelMapper.IsFinite(px) || !PixelMapper.IsFinite(py))
                {
                    continue;
                }

                cellX = (int)(px - prLeft);
                cellY = (int)(py - prTop);
                if (cellX == plotW)
                {
                    cellX = plotW - 1;
                }

                if (cellY == plotH)
                {
                    cellY = plotH - 1;
                }
            }

            if ((uint)cellX >= (uint)plotW || (uint)cellY >= (uint)plotH)
            {
                continue;
            }

            if (radius <= 0)
            {
                pixels[(cellY * plotW) + cellX] = bgra;
            }
            else if (radius == 1)
            {
                StampRadius1(pixels, plotW, plotH, cellX, cellY, bgra, isCircle);
            }
            else
            {
                StampRadiusN(pixels, plotW, plotH, cellX, cellY, radius, rSq, bgra, isCircle);
            }
        }

        Marshal.Copy(pixels, 0, _rasterBitmap!.GetPixels(), plotW * plotH);
        ctx.Canvas.DrawBitmap(_rasterBitmap, pr.Left, pr.Top);
    }

    private static void StampRadius1(int[] pixels, int w, int h, int cx, int cy, int bgra, bool isCircle)
    {
        var row = cy * w;
        pixels[row + cx] = bgra;
        if (cx > 0)
        {
            pixels[row + cx - 1] = bgra;
        }

        if (cx + 1 < w)
        {
            pixels[row + cx + 1] = bgra;
        }

        if (cy > 0)
        {
            var top = row - w;
            pixels[top + cx] = bgra;
            if (!isCircle)
            {
                if (cx > 0)
                {
                    pixels[top + cx - 1] = bgra;
                }

                if (cx + 1 < w)
                {
                    pixels[top + cx + 1] = bgra;
                }
            }
        }

        if (cy + 1 < h)
        {
            var bot = row + w;
            pixels[bot + cx] = bgra;
            if (!isCircle)
            {
                if (cx > 0)
                {
                    pixels[bot + cx - 1] = bgra;
                }

                if (cx + 1 < w)
                {
                    pixels[bot + cx + 1] = bgra;
                }
            }
        }
    }

    private static void StampRadiusN(int[] pixels, int w, int h, int cx, int cy, int r, int rSq, int bgra, bool isCircle)
    {
        var yMin = Math.Max(0, cy - r);
        var yMax = Math.Min(h - 1, cy + r);
        var xMin = Math.Max(0, cx - r);
        var xMax = Math.Min(w - 1, cx + r);

        for (var y = yMin; y <= yMax; y++)
        {
            var dy = y - cy;
            var dySq = dy * dy;
            var row = y * w;
            for (var x = xMin; x <= xMax; x++)
            {
                if (isCircle)
                {
                    var dx = x - cx;
                    if ((dx * dx) + dySq > rSq)
                    {
                        continue;
                    }
                }

                pixels[row + x] = bgra;
            }
        }
    }

    private static void RenderVector(
        RenderContext ctx,
        ScatterSeries ss,
        IAxis<double> yAxis,
        FRange xr,
        FRange yr,
        SKRect pr,
        float size,
        ColorRgba c)
    {
        var half = size * 0.5f;
        var minX = pr.Left - half;
        var maxX = pr.Right + half;
        var minY = pr.Top - half;
        var maxY = pr.Bottom + half;

        using var mp = new SKPaint
        {
            IsAntialias = size > 3,
            Style = SKPaintStyle.Fill,
            StrokeWidth = (float)Math.Max(1.0, ss.StrokeThickness),
            Color = new SKColor(c.R, c.G, c.B, c.A)
        };
        using var scratchPath = ss.MarkerShape is MarkerShape.Triangle or MarkerShape.Diamond ? new SKPath() : null;

        for (var i = 0; i < ss.Data.Count; i++)
        {
            var p = ss.Data[i];
            var px = PixelMapper.X(p.X, ctx.Model.XAxis, xr, pr);
            var py = PixelMapper.Y(p.Y, yAxis, yr, pr);
            if (!PixelMapper.IsFinite(px) || !PixelMapper.IsFinite(py))
            {
                continue;
            }

            if (px < minX || px > maxX || py < minY || py > maxY)
            {
                continue;
            }

            MarkerRenderer.Draw(ctx.Canvas, ss.MarkerShape, px, py, half, mp, scratchPath);
        }
    }

    private void EnsureRasterBuffer(int width, int height)
    {
        if (_rasterBitmap != null && _rasterWidth == width && _rasterHeight == height)
        {
            return;
        }

        ReleaseRasterBuffer();

        _rasterPixels = new int[width * height];
        var info = new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
        _rasterBitmap = new SKBitmap(info);
        _rasterWidth = width;
        _rasterHeight = height;
    }

    private void ReleaseRasterBuffer()
    {
        _rasterBitmap?.Dispose();
        _rasterBitmap = null;
        _rasterPixels = null;
        _rasterWidth = 0;
        _rasterHeight = 0;
    }
}
