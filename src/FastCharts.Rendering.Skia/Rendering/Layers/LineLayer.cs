using System;
using System.Collections.Generic;
using FastCharts.Core.Axes;
using FastCharts.Core.Series;
using FastCharts.Core.Utilities;
using FastCharts.Rendering.Skia.Helpers;
using SkiaSharp;

namespace FastCharts.Rendering.Skia.Rendering.Layers;

internal sealed class LineLayer : ISeriesSubLayer, IDisposable
{
    private readonly Dictionary<LineSeries, LineGeometryCacheEntry> _cache = new();
    private readonly List<LineSeries> _sweepList = new();

    public void Render(RenderContext ctx)
    {
        var seriesList = ctx.Model.Series;
        for (var i = 0; i < seriesList.Count; i++)
        {
            if (seriesList[i] is LineSeries ls && ls is not AreaSeries && ls is not StepLineSeries)
            {
                RenderSingle(ctx, ls);
            }
        }

        SweepUnseen();
    }

    public void RenderSingle(RenderContext ctx, LineSeries ls)
    {
        if (ls.IsEmpty || !ls.IsVisible)
        {
            return;
        }

        var model = ctx.Model;
        var pr = ctx.PlotRect;
        var c = SeriesColorResolver.ResolveSeriesColor(model, ls, model.Theme.SeriesPalette);
        using var sp = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = (float)ls.StrokeThickness,
            Color = new SKColor(c.R, c.G, c.B, c.A)
        };

        LineGeometryCacheEntry geometry;
        lock (ls.SyncRoot)
        {
            if (ls.IsEmpty)
            {
                return;
            }

            geometry = GetOrBuildGeometry(ctx, ls, pr);
        }

        geometry.Seen = true;

        ctx.Canvas.Save();
        ctx.Canvas.ClipRect(pr);
        ctx.Canvas.DrawPath(geometry.Path, sp);

        if (ls.ShowMarkers)
        {
            DrawMarkers(ctx.Canvas, pr, ls, geometry.Pixels, c.R, c.G, c.B, c.A);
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

    private LineGeometryCacheEntry GetOrBuildGeometry(RenderContext ctx, LineSeries ls, SKRect pr)
    {
        var model = ctx.Model;
        var useSecondary = ls.YAxisIndex == 1 && model.YAxisSecondary != null && ctx.SecondaryYRange.HasValue;
        var yAxis = useSecondary ? model.YAxisSecondary! : model.YAxis;
        var xr = ctx.XRange;
        var yr = useSecondary ? ctx.SecondaryYRange!.Value : ctx.YRange;

        if (!_cache.TryGetValue(ls, out var geometry))
        {
            geometry = new LineGeometryCacheEntry();
            _cache[ls] = geometry;
        }

        var xInverted = AxisCoordinates.IsInverted(model.XAxis);
        var yInverted = AxisCoordinates.IsInverted(yAxis);

        var upToDate =
            geometry.DataVersion == ls.DataVersion &&
            geometry.DataCount == ls.Data.Count &&
            geometry.Smoothing == ls.Smoothing &&
            geometry.YAxisIndex == ls.YAxisIndex &&
            ReferenceEquals(geometry.XAxis, model.XAxis) &&
            ReferenceEquals(geometry.YAxis, yAxis) &&
            geometry.XInverted == xInverted &&
            geometry.YInverted == yInverted &&
            geometry.PlotRect == pr &&
            DoubleUtils.AreExact(geometry.XMin, xr.Min) && DoubleUtils.AreExact(geometry.XMax, xr.Max) &&
            DoubleUtils.AreExact(geometry.YMin, yr.Min) && DoubleUtils.AreExact(geometry.YMax, yr.Max);

        if (upToDate)
        {
            return geometry;
        }

        var plotPixelWidth = Math.Max(1, (int)pr.Width);
        var renderData = ls.GetRenderData(plotPixelWidth, xr);

        var pixels = geometry.Pixels.Length == renderData.Count ? geometry.Pixels : new SKPoint[renderData.Count];
        for (var i = 0; i < renderData.Count; i++)
        {
            var pt = renderData[i];
            pixels[i] = new SKPoint(
                PixelMapper.X(pt.X, model.XAxis, xr, pr),
                PixelMapper.Y(pt.Y, yAxis, yr, pr));
        }

        geometry.Path.Rewind();
        if (ls.Smoothing == LineSmoothing.Spline && pixels.Length >= 3)
        {
            BuildSplinePath(geometry.Path, pixels);
        }
        else
        {
            BuildPolylinePath(geometry.Path, pixels);
        }

        geometry.Pixels = pixels;
        geometry.DataVersion = ls.DataVersion;
        geometry.DataCount = ls.Data.Count;
        geometry.Smoothing = ls.Smoothing;
        geometry.YAxisIndex = ls.YAxisIndex;
        geometry.XAxis = model.XAxis;
        geometry.YAxis = yAxis;
        geometry.XInverted = xInverted;
        geometry.YInverted = yInverted;
        geometry.PlotRect = pr;
        geometry.XMin = xr.Min;
        geometry.XMax = xr.Max;
        geometry.YMin = yr.Min;
        geometry.YMax = yr.Max;

        return geometry;
    }

    private static void BuildPolylinePath(SKPath path, IReadOnlyList<SKPoint> pixels)
    {
        var started = false;
        for (var i = 0; i < pixels.Count; i++)
        {
            var p = pixels[i];
            if (!PixelMapper.IsFinite(p))
            {
                started = false;
                continue;
            }

            if (!started)
            {
                path.MoveTo(p);
                started = true;
            }
            else
            {
                path.LineTo(p);
            }
        }
    }

    /// <summary>
    /// Smooth curve through finite contiguous runs: Catmull-Rom spline converted to cubic Beziers.
    /// Non-finite points break the curve into separate segments cleanly.
    /// </summary>
    private static void BuildSplinePath(SKPath path, IReadOnlyList<SKPoint> pixels)
    {
        var count = pixels.Count;
        var segStart = 0;

        while (segStart < count)
        {
            while (segStart < count && !PixelMapper.IsFinite(pixels[segStart]))
            {
                segStart++;
            }

            if (segStart >= count)
            {
                break;
            }

            var segEnd = segStart;
            while (segEnd < count && PixelMapper.IsFinite(pixels[segEnd]))
            {
                segEnd++;
            }

            var segLen = segEnd - segStart;
            path.MoveTo(pixels[segStart]);
            if (segLen == 2)
            {
                path.LineTo(pixels[segStart + 1]);
            }
            else if (segLen >= 3)
            {
                for (var i = segStart; i < segEnd - 1; i++)
                {
                    var p0 = pixels[i == segStart ? segStart : i - 1];
                    var p1 = pixels[i];
                    var p2 = pixels[i + 1];
                    var p3 = pixels[i + 2 < segEnd ? i + 2 : segEnd - 1];

                    var c1 = new SKPoint(p1.X + ((p2.X - p0.X) / 6f), p1.Y + ((p2.Y - p0.Y) / 6f));
                    var c2 = new SKPoint(p2.X - ((p3.X - p1.X) / 6f), p2.Y - ((p3.Y - p1.Y) / 6f));
                    path.CubicTo(c1, c2, p2);
                }
            }

            segStart = segEnd;
        }
    }

    private static void DrawMarkers(SKCanvas canvas, SKRect pr, LineSeries ls, IReadOnlyList<SKPoint> pixels, byte r, byte g, byte b, byte a)
    {
        var size = (float)ls.MarkerSize;
        if (size < 1f)
        {
            size = 1f;
        }

        var half = size * 0.5f;
        var minX = pr.Left - half;
        var maxX = pr.Right + half;
        var minY = pr.Top - half;
        var maxY = pr.Bottom + half;

        using var mp = new SKPaint
        {
            IsAntialias = size > 3,
            Style = SKPaintStyle.Fill,
            StrokeWidth = (float)Math.Max(1.0, ls.StrokeThickness),
            Color = new SKColor(r, g, b, a)
        };
        using var scratchPath = ls.MarkerShape is MarkerShape.Triangle or MarkerShape.Diamond ? new SKPath() : null;

        for (var i = 0; i < pixels.Count; i++)
        {
            var pt = pixels[i];
            if (!PixelMapper.IsFinite(pt) || pt.X < minX || pt.X > maxX || pt.Y < minY || pt.Y > maxY)
            {
                continue;
            }

            MarkerRenderer.Draw(canvas, ls.MarkerShape, pt.X, pt.Y, half, mp, scratchPath);
        }
    }
}
