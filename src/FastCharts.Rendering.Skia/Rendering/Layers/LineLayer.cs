using System;
using System.Collections.Generic;
using FastCharts.Core.Axes;
using FastCharts.Core.Primitives;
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
        using var pathEffect = CreateLinePathEffect(ls.LineStyle);
        using var sp = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = (float)ls.StrokeThickness,
            Color = new SKColor(c.R, c.G, c.B, c.A),
            PathEffect = pathEffect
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
        var rawX = new double[renderData.Count];
        var rawY = new double[renderData.Count];
        var needsSegmentClipping = false;
        const double safeLimit = 1e5;

        for (var i = 0; i < renderData.Count; i++)
        {
            var pt = renderData[i];
            var tx = AxisCoordinates.ToNormalized(model.XAxis, xr, pt.X);
            var ty = AxisCoordinates.ToNormalized(yAxis, yr, pt.Y);
            var rx = double.IsNaN(tx) ? double.NaN : pr.Left + (tx * pr.Width);
            var ry = double.IsNaN(ty) ? double.NaN : pr.Bottom - (ty * pr.Height);
            rawX[i] = rx;
            rawY[i] = ry;

            if (!double.IsNaN(rx) && !double.IsNaN(ry) &&
                (Math.Abs(rx) > safeLimit || Math.Abs(ry) > safeLimit))
            {
                needsSegmentClipping = true;
            }

            pixels[i] = new SKPoint(
                PixelMapper.X(pt.X, model.XAxis, xr, pr),
                PixelMapper.Y(pt.Y, yAxis, yr, pr));
        }

        geometry.Path.Rewind();
        if (ls.Smoothing == LineSmoothing.Spline && pixels.Length >= 3)
        {
            BuildSplinePath(geometry.Path, pixels);
        }
        else if (needsSegmentClipping)
        {
            BuildClippedPolylinePath(geometry.Path, rawX, rawY, pr);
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

    private static SKPathEffect? CreateLinePathEffect(LineStyle style)
    {
        return style switch
        {
            LineStyle.Dashed => SKPathEffect.CreateDash(new float[] { 8, 4 }, 0),
            LineStyle.Dotted => SKPathEffect.CreateDash(new float[] { 2, 2 }, 0),
            LineStyle.DashDot => SKPathEffect.CreateDash(new float[] { 8, 4, 2, 4 }, 0),
            _ => null
        };
    }

    /// <summary>
    /// Clips line segments in double precision using Liang-Barsky before converting to Skia float,
    /// preserving exact slopes under extreme zoom where raw pixel coordinates exceed float limits.
    /// </summary>
    private static void BuildClippedPolylinePath(SKPath path, double[] rawX, double[] rawY, SKRect pr)
    {
        const double pad = 16.0;
        var clipLeft = pr.Left - pad;
        var clipRight = pr.Right + pad;
        var clipTop = pr.Top - pad;
        var clipBottom = pr.Bottom + pad;

        var hasLast = false;
        var lastEndX = 0f;
        var lastEndY = 0f;

        for (var i = 1; i < rawX.Length; i++)
        {
            var x0 = rawX[i - 1];
            var y0 = rawY[i - 1];
            var x1 = rawX[i];
            var y1 = rawY[i];
            if (double.IsNaN(x0) || double.IsInfinity(x0) || double.IsNaN(y0) || double.IsInfinity(y0) ||
                double.IsNaN(x1) || double.IsInfinity(x1) || double.IsNaN(y1) || double.IsInfinity(y1))
            {
                hasLast = false;
                continue;
            }

            if (!ClipSegmentLiangBarsky(
                x0, y0, x1, y1,
                clipLeft, clipTop, clipRight, clipBottom,
                out var cx0, out var cy0, out var cx1, out var cy1))
            {
                hasLast = false;
                continue;
            }

            var sx0 = (float)cx0;
            var sy0 = (float)cy0;
            var sx1 = (float)cx1;
            var sy1 = (float)cy1;
            if (!hasLast || Math.Abs(sx0 - lastEndX) > 1e-3f || Math.Abs(sy0 - lastEndY) > 1e-3f)
            {
                path.MoveTo(sx0, sy0);
            }

            path.LineTo(sx1, sy1);
            lastEndX = sx1;
            lastEndY = sy1;
            hasLast = true;
        }
    }

    private static bool ClipSegmentLiangBarsky(
        double x0, double y0, double x1, double y1,
        double xmin, double ymin, double xmax, double ymax,
        out double cx0, out double cy0, out double cx1, out double cy1)
    {
        var dx = x1 - x0;
        var dy = y1 - y0;
        var t0 = 0.0;
        var t1 = 1.0;

        if (ClipEdge(-dx, x0 - xmin, ref t0, ref t1) &&
            ClipEdge(dx, xmax - x0, ref t0, ref t1) &&
            ClipEdge(-dy, y0 - ymin, ref t0, ref t1) &&
            ClipEdge(dy, ymax - y0, ref t0, ref t1))
        {
            cx0 = x0 + (t0 * dx);
            cy0 = y0 + (t0 * dy);
            cx1 = x0 + (t1 * dx);
            cy1 = y0 + (t1 * dy);
            return true;
        }

        cx0 = cy0 = cx1 = cy1 = 0;
        return false;
    }

    private static bool ClipEdge(double p, double q, ref double t0, ref double t1)
    {
        if (DoubleUtils.IsZero(p, 0.0))
        {
            return q >= 0.0;
        }

        var r = q / p;
        if (p < 0.0)
        {
            if (r > t1)
            {
                return false;
            }

            if (r > t0)
            {
                t0 = r;
            }
        }
        else
        {
            if (r < t0)
            {
                return false;
            }

            if (r < t1)
            {
                t1 = r;
            }
        }

        return true;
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
