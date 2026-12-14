using System;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Axes;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using FastCharts.Rendering.Skia.Helpers;
using SkiaSharp;

namespace FastCharts.Rendering.Skia.Rendering.Layers;

internal sealed class BarLayer : ISeriesSubLayer
{
    private BarPixelBucket[] _buckets = Array.Empty<BarPixelBucket>();

    public void Render(RenderContext ctx)
    {
        for (var i = 0; i < ctx.Model.Series.Count; i++)
        {
            if (ctx.Model.Series[i] is BarSeries bs)
            {
                RenderSingle(ctx, bs);
            }
        }
    }

    public void ClearCache()
    {
        _buckets = Array.Empty<BarPixelBucket>();
    }

    public void RenderSingle(RenderContext ctx, BarSeries bs)
    {
        if (bs.IsEmpty || !bs.IsVisible)
        {
            return;
        }

        var model = ctx.Model;
        var pr = ctx.PlotRect;
        var useSecondary = bs.YAxisIndex == 1 && model.YAxisSecondary != null && ctx.SecondaryYRange.HasValue;
        var yAxis = useSecondary ? model.YAxisSecondary! : model.YAxis;
        var xr = ctx.XRange;
        var yr = useSecondary ? ctx.SecondaryYRange!.Value : ctx.YRange;

        lock (bs.SyncRoot)
        {
            if (bs.IsEmpty)
            {
                return;
            }

            var c = SeriesColorResolver.ResolveSeriesColor(model, bs, model.Theme.SeriesPalette);
            var alpha = (byte)(RenderMath.Clamp01(bs.FillOpacity) * c.A);
            var drawStroke = bs.StrokeThickness > 0;
            using var fillPaint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill, Color = new SKColor(c.R, c.G, c.B, alpha) };
            using var strokePaint = drawStroke
                ? new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = (float)bs.StrokeThickness, Color = new SKColor(c.R, c.G, c.B, c.A) }
                : null;

            var y0 = PixelMapper.Y(bs.Baseline, yAxis, yr, pr);
            if (!PixelMapper.IsFinite(y0))
            {
                y0 = pr.Bottom;
            }

            var plotW = (int)Math.Ceiling(pr.Width);
            ctx.Canvas.Save();
            ctx.Canvas.ClipRect(pr);

            if (plotW > 0 && bs.Data.Count > plotW * 2 && HasMoreVisibleThan(bs.Data, xr, plotW * 2))
            {
                RenderAggregated(ctx, bs, yAxis, xr, yr, pr, plotW, y0, fillPaint, strokePaint);
            }
            else
            {
                RenderDetailed(ctx, bs, yAxis, xr, yr, pr, y0, fillPaint, strokePaint);
            }

            ctx.Canvas.Restore();
        }
    }

    private static bool HasMoreVisibleThan(System.Collections.Generic.IList<BarPoint> data, FRange xr, int limit)
    {
        var count = 0;
        for (var i = 0; i < data.Count; i++)
        {
            var x = data[i].X;
            if (x >= xr.Min && x <= xr.Max && ++count > limit)
            {
                return true;
            }
        }

        return false;
    }

    private void RenderAggregated(
        RenderContext ctx,
        BarSeries bs,
        IAxis<double> yAxis,
        FRange xr,
        FRange yr,
        SKRect pr,
        int plotW,
        float y0,
        SKPaint fillPaint,
        SKPaint? strokePaint)
    {
        if (_buckets.Length < plotW)
        {
            _buckets = new BarPixelBucket[plotW];
        }
        else
        {
            Array.Clear(_buckets, 0, plotW);
        }

        var xAxis = ctx.Model.XAxis;
        var data = bs.Data;
        var xSpan = xr.Max - xr.Min;
        var ySpan = yr.Max - yr.Min;
        var canUseFastLinear = AxisCoordinates.IsLinear(xAxis) && AxisCoordinates.IsLinear(yAxis)
            && !double.IsInfinity(xSpan) && xSpan > 0
            && !double.IsInfinity(ySpan) && ySpan > 0;
        var xInverted = AxisCoordinates.IsInverted(xAxis);
        var yInverted = AxisCoordinates.IsInverted(yAxis);
        var invXSpan = canUseFastLinear ? (double)pr.Width / xSpan : 0.0;
        var invYSpan = canUseFastLinear ? (double)pr.Height / ySpan : 0.0;
        var prTop = pr.Top;
        var prBottom = pr.Bottom;

        for (var i = 0; i < data.Count; i++)
        {
            var p = data[i];
            if (double.IsNaN(p.X) || double.IsInfinity(p.X) || double.IsNaN(p.Y) || double.IsInfinity(p.Y))
            {
                continue;
            }

            if (p.X < xr.Min || p.X > xr.Max)
            {
                continue;
            }

            int col;
            float py;
            if (canUseFastLinear)
            {
                var offset = (p.X - xr.Min) * invXSpan;
                col = xInverted ? (int)(pr.Width - offset) : (int)offset;
                py = yInverted
                    ? (float)(prTop + ((p.Y - yr.Min) * invYSpan))
                    : (float)(prBottom - ((p.Y - yr.Min) * invYSpan));
            }
            else
            {
                var px = PixelMapper.X(p.X, xAxis, xr, pr);
                py = PixelMapper.Y(p.Y, yAxis, yr, pr);
                if (!PixelMapper.IsFinite(px) || !PixelMapper.IsFinite(py))
                {
                    continue;
                }

                col = (int)(px - pr.Left);
            }

            if (col == plotW)
            {
                col = plotW - 1;
            }

            if ((uint)col >= (uint)plotW)
            {
                continue;
            }

            ref var bucket = ref _buckets[col];
            if (!bucket.HasData)
            {
                bucket.HasData = true;
                bucket.MinY = Math.Min(y0, py);
                bucket.MaxY = Math.Max(y0, py);
            }
            else
            {
                if (py < bucket.MinY)
                {
                    bucket.MinY = py;
                }

                if (py > bucket.MaxY)
                {
                    bucket.MaxY = py;
                }
            }
        }

        for (var col = 0; col < plotW; col++)
        {
            ref var bucket = ref _buckets[col];
            if (!bucket.HasData)
            {
                continue;
            }

            var h = bucket.MaxY - bucket.MinY;
            if (h <= 0f)
            {
                continue;
            }

            var rect = SKRect.Create(pr.Left + col, bucket.MinY, 1f, h);
            ctx.Canvas.DrawRect(rect, fillPaint);
            if (strokePaint != null)
            {
                ctx.Canvas.DrawRect(rect, strokePaint);
            }
        }
    }

    private static void RenderDetailed(
        RenderContext ctx,
        BarSeries bs,
        IAxis<double> yAxis,
        FRange xr,
        FRange yr,
        SKRect pr,
        float y0,
        SKPaint fillPaint,
        SKPaint? strokePaint)
    {
        var model = ctx.Model;
        var groupCount = Math.Max(1, bs.GroupCount.GetValueOrDefault(1));
        var groupIndex = Math.Max(0, Math.Min(groupCount - 1, bs.GroupIndex.GetValueOrDefault(0)));
        const double innerGap = 0.9;
        double? autoWidth = null;

        for (var i = 0; i < bs.Data.Count; i++)
        {
            var p = bs.Data[i];
            if (double.IsNaN(p.X) || double.IsInfinity(p.X) || double.IsNaN(p.Y) || double.IsInfinity(p.Y))
            {
                continue;
            }

            double bandW;
            if (bs.Width.HasValue)
            {
                bandW = bs.Width.Value;
            }
            else if (p.Width.HasValue && p.Width.Value > 0)
            {
                bandW = p.Width.Value;
            }
            else
            {
                autoWidth ??= bs.GetAutoWidth();
                bandW = autoWidth.Value;
            }

            var halfBand = bandW * 0.5;
            if (p.X + halfBand < xr.Min || p.X - halfBand > xr.Max)
            {
                continue;
            }

            var slotW = bandW / groupCount;
            var effW = slotW * innerGap;
            var groupOffset = ((groupIndex + 0.5) - (groupCount * 0.5)) * slotW;
            var xL = PixelMapper.X(p.X + groupOffset - (effW * 0.5), model.XAxis, xr, pr);
            var xR = PixelMapper.X(p.X + groupOffset + (effW * 0.5), model.XAxis, xr, pr);
            var y1 = PixelMapper.Y(p.Y, yAxis, yr, pr);
            if (!PixelMapper.IsFinite(xL) || !PixelMapper.IsFinite(xR) || !PixelMapper.IsFinite(y1))
            {
                continue;
            }

            var rect = SKRect.Create(Math.Min(xL, xR), Math.Min(y0, y1), Math.Abs(xR - xL), Math.Abs(y1 - y0));
            if (rect.Width <= 0 || rect.Height <= 0)
            {
                continue;
            }

            ctx.Canvas.DrawRect(rect, fillPaint);
            if (strokePaint != null)
            {
                ctx.Canvas.DrawRect(rect, strokePaint);
            }
        }
    }
}
