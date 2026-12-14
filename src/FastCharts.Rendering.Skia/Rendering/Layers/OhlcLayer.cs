using System;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Axes;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using SkiaSharp;

namespace FastCharts.Rendering.Skia.Rendering.Layers;

internal sealed class OhlcLayer : ISeriesSubLayer
{
    private OhlcPixelBucket[] _buckets = Array.Empty<OhlcPixelBucket>();

    public void Render(RenderContext ctx)
    {
        for (var i = 0; i < ctx.Model.Series.Count; i++)
        {
            if (ctx.Model.Series[i] is OhlcSeries os)
            {
                RenderSingle(ctx, os);
            }
        }
    }

    public void ClearCache()
    {
        _buckets = Array.Empty<OhlcPixelBucket>();
    }

    public void RenderSingle(RenderContext ctx, OhlcSeries os)
    {
        if (os.IsEmpty || !os.IsVisible)
        {
            return;
        }

        var model = ctx.Model;
        var pr = ctx.PlotRect;
        var palette = model.Theme.SeriesPalette;
        var paletteCount = palette?.Count ?? 0;
        var useSecondary = os.YAxisIndex == 1 && model.YAxisSecondary != null && ctx.SecondaryYRange.HasValue;
        var yAxis = useSecondary ? model.YAxisSecondary! : model.YAxis;
        var xr = ctx.XRange;
        var yr = useSecondary ? ctx.SecondaryYRange!.Value : ctx.YRange;

        lock (os.SyncRoot)
        {
            if (os.IsEmpty)
            {
                return;
            }

            var cUp = os.BullColor ?? model.Theme.PrimarySeriesColor;
            var cDown = os.BearColor ?? ((paletteCount > 1 && palette != null)
                ? palette[1]
                : new ColorRgba((byte)(cUp.R * 0.7), (byte)(cUp.G * 0.3), (byte)(cUp.B * 0.3), cUp.A));
            var wickStroke = (float)Math.Max(1.0, os.WickThickness);
            var upFillAlpha = (byte)(RenderMath.Clamp01(os.UpFillOpacity) * cUp.A);
            var downFillAlpha = (byte)(RenderMath.Clamp01(os.DownFillOpacity) * cDown.A);

            using var upWick = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = wickStroke, Color = new SKColor(cUp.R, cUp.G, cUp.B, cUp.A) };
            using var downWick = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = wickStroke, Color = new SKColor(cDown.R, cDown.G, cDown.B, cDown.A) };
            using var upBodyFill = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill, Color = new SKColor(cUp.R, cUp.G, cUp.B, upFillAlpha) };
            using var downBodyFill = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill, Color = new SKColor(cDown.R, cDown.G, cDown.B, downFillAlpha) };
            using var upBodyStroke = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = new SKColor(cUp.R, cUp.G, cUp.B, cUp.A) };
            using var downBodyStroke = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = new SKColor(cDown.R, cDown.G, cDown.B, cDown.A) };

            var plotW = (int)Math.Ceiling(pr.Width);
            ctx.Canvas.Save();
            ctx.Canvas.ClipRect(pr);

            if (plotW > 0 && os.Data.Count > plotW * 2 && HasMoreVisibleThan(os.Data, xr, plotW * 2))
            {
                RenderAggregated(ctx, os, yAxis, xr, yr, pr, plotW, cUp, cDown, upWick, downWick, upBodyFill, downBodyFill, upBodyStroke, downBodyStroke);
            }
            else
            {
                RenderDetailed(ctx, os, yAxis, xr, yr, pr, cUp, cDown, upWick, downWick, upBodyFill, downBodyFill, upBodyStroke, downBodyStroke);
            }

            ctx.Canvas.Restore();
        }
    }

    private static bool HasMoreVisibleThan(System.Collections.Generic.IList<OhlcPoint> data, FRange xr, int limit)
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
        OhlcSeries os,
        IAxis<double> yAxis,
        FRange xr,
        FRange yr,
        SKRect pr,
        int plotW,
        ColorRgba cUp,
        ColorRgba cDown,
        SKPaint upWick,
        SKPaint downWick,
        SKPaint upBodyFill,
        SKPaint downBodyFill,
        SKPaint upBodyStroke,
        SKPaint downBodyStroke)
    {
        if (_buckets.Length < plotW)
        {
            _buckets = new OhlcPixelBucket[plotW];
        }
        else
        {
            Array.Clear(_buckets, 0, plotW);
        }

        var xAxis = ctx.Model.XAxis;
        var data = os.Data;
        var maxVolume = 0.0;
        var xSpan = xr.Max - xr.Min;
        var canUseFastLinear = AxisCoordinates.IsLinear(xAxis) && !double.IsInfinity(xSpan) && xSpan > 0;
        var xInverted = AxisCoordinates.IsInverted(xAxis);
        var invXSpan = canUseFastLinear ? (double)pr.Width / xSpan : 0.0;

        for (var i = 0; i < data.Count; i++)
        {
            var p = data[i];
            if (double.IsNaN(p.X) || double.IsInfinity(p.X) || p.X < xr.Min || p.X > xr.Max)
            {
                continue;
            }

            if (double.IsNaN(p.Open) || double.IsNaN(p.High) || double.IsNaN(p.Low) || double.IsNaN(p.Close))
            {
                continue;
            }

            int col;
            if (canUseFastLinear)
            {
                var offset = (p.X - xr.Min) * invXSpan;
                col = xInverted ? (int)(pr.Width - offset) : (int)offset;
            }
            else
            {
                var xC = PixelMapper.X(p.X, xAxis, xr, pr);
                if (!PixelMapper.IsFinite(xC))
                {
                    continue;
                }

                col = (int)(xC - pr.Left);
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
                bucket.Open = p.Open;
                bucket.High = p.High;
                bucket.Low = p.Low;
                bucket.Close = p.Close;
                bucket.Volume = p.Volume.HasValue && p.Volume.Value > 0 && !double.IsNaN(p.Volume.Value) && !double.IsInfinity(p.Volume.Value)
                    ? p.Volume.Value
                    : 0.0;
            }
            else
            {
                if (p.High > bucket.High)
                {
                    bucket.High = p.High;
                }

                if (p.Low < bucket.Low)
                {
                    bucket.Low = p.Low;
                }

                bucket.Close = p.Close;
                if (p.Volume.HasValue && p.Volume.Value > 0 && !double.IsNaN(p.Volume.Value) && !double.IsInfinity(p.Volume.Value))
                {
                    bucket.Volume += p.Volume.Value;
                }
            }

            if (bucket.Volume > maxVolume)
            {
                maxVolume = bucket.Volume;
            }
        }

        if (os.ShowVolume && maxVolume > 0)
        {
            var ratio = Math.Max(0.05, Math.Min(0.5, RenderMath.Clamp01(os.VolumePaneRatio)));
            var paneHeight = pr.Height * (float)ratio;
            var baseline = pr.Bottom;
            var alpha = (byte)(RenderMath.Clamp01(os.VolumeOpacity) * 255);
            using var volUp = new SKPaint { IsAntialias = false, Style = SKPaintStyle.Fill, Color = new SKColor(cUp.R, cUp.G, cUp.B, alpha) };
            using var volDown = new SKPaint { IsAntialias = false, Style = SKPaintStyle.Fill, Color = new SKColor(cDown.R, cDown.G, cDown.B, alpha) };

            for (var col = 0; col < plotW; col++)
            {
                ref var bucket = ref _buckets[col];
                if (!bucket.HasData || bucket.Volume <= 0)
                {
                    continue;
                }

                var h = (float)(bucket.Volume / maxVolume) * paneHeight;
                var x = pr.Left + col;
                ctx.Canvas.DrawRect(SKRect.Create(x, baseline - h, 1f, h), bucket.Close >= bucket.Open ? volUp : volDown);
            }
        }

        for (var col = 0; col < plotW; col++)
        {
            ref var bucket = ref _buckets[col];
            if (!bucket.HasData)
            {
                continue;
            }

            var xC = pr.Left + col + 0.5f;
            var yOpen = PixelMapper.Y(bucket.Open, yAxis, yr, pr);
            var yHigh = PixelMapper.Y(bucket.High, yAxis, yr, pr);
            var yLow = PixelMapper.Y(bucket.Low, yAxis, yr, pr);
            var yClose = PixelMapper.Y(bucket.Close, yAxis, yr, pr);

            if (!PixelMapper.IsFinite(yHigh) || !PixelMapper.IsFinite(yLow))
            {
                continue;
            }

            var up = bucket.Close >= bucket.Open;
            ctx.Canvas.DrawLine(xC, yHigh, xC, yLow, up ? upWick : downWick);

            var top = Math.Min(yOpen, yClose);
            var bot = Math.Max(yOpen, yClose);
            var rect = SKRect.Create(pr.Left + col, top, 1f, Math.Max(1f, bot - top));
            if (os.Filled)
            {
                ctx.Canvas.DrawRect(rect, up ? upBodyFill : downBodyFill);
            }

            ctx.Canvas.DrawRect(rect, up ? upBodyStroke : downBodyStroke);
        }
    }

    private static void RenderDetailed(
        RenderContext ctx,
        OhlcSeries os,
        IAxis<double> yAxis,
        FRange xr,
        FRange yr,
        SKRect pr,
        ColorRgba cUp,
        ColorRgba cDown,
        SKPaint upWick,
        SKPaint downWick,
        SKPaint upBodyFill,
        SKPaint downBodyFill,
        SKPaint upBodyStroke,
        SKPaint downBodyStroke)
    {
        var model = ctx.Model;
        var w = os.GetWidthFor(0);
        var half = w * 0.5;
        var halfBody = half * 0.7;

        if (os.ShowVolume)
        {
            RenderVolume(ctx, os, cUp, cDown, halfBody, xr);
        }

        for (var i = 0; i < os.Data.Count; i++)
        {
            var p = os.Data[i];
            if (double.IsNaN(p.X) || double.IsInfinity(p.X) || p.X + half < xr.Min || p.X - half > xr.Max)
            {
                continue;
            }

            if (double.IsNaN(p.Open) || double.IsNaN(p.High) || double.IsNaN(p.Low) || double.IsNaN(p.Close))
            {
                continue;
            }

            var xC = PixelMapper.X(p.X, model.XAxis, xr, pr);
            var xL = PixelMapper.X(p.X - halfBody, model.XAxis, xr, pr);
            var xR = PixelMapper.X(p.X + halfBody, model.XAxis, xr, pr);
            var yOpen = PixelMapper.Y(p.Open, yAxis, yr, pr);
            var yHigh = PixelMapper.Y(p.High, yAxis, yr, pr);
            var yLow = PixelMapper.Y(p.Low, yAxis, yr, pr);
            var yClose = PixelMapper.Y(p.Close, yAxis, yr, pr);

            if (!PixelMapper.IsFinite(xC) || !PixelMapper.IsFinite(yHigh) || !PixelMapper.IsFinite(yLow))
            {
                continue;
            }

            var up = p.Close >= p.Open;
            ctx.Canvas.DrawLine(xC, yHigh, xC, yLow, up ? upWick : downWick);

            var top = Math.Min(yOpen, yClose);
            var bot = Math.Max(yOpen, yClose);
            var rect = SKRect.Create(Math.Min(xL, xR), top, Math.Abs(xR - xL), bot - top);
            if (os.Filled)
            {
                ctx.Canvas.DrawRect(rect, up ? upBodyFill : downBodyFill);
            }

            ctx.Canvas.DrawRect(rect, up ? upBodyStroke : downBodyStroke);
        }
    }

    private static void RenderVolume(RenderContext ctx, OhlcSeries os, ColorRgba cUp, ColorRgba cDown, double halfBody, FRange xr)
    {
        var model = ctx.Model;
        var pr = ctx.PlotRect;

        var maxVolume = 0.0;
        for (var i = 0; i < os.Data.Count; i++)
        {
            var p = os.Data[i];
            if (p.X + halfBody < xr.Min || p.X - halfBody > xr.Max)
            {
                continue;
            }

            var v = p.Volume;
            if (v.HasValue && !double.IsNaN(v.Value) && !double.IsInfinity(v.Value) && v.Value > maxVolume)
            {
                maxVolume = v.Value;
            }
        }

        if (maxVolume <= 0)
        {
            return;
        }

        var ratio = Math.Max(0.05, Math.Min(0.5, RenderMath.Clamp01(os.VolumePaneRatio)));
        var paneHeight = pr.Height * (float)ratio;
        var baseline = pr.Bottom;
        var alpha = (byte)(RenderMath.Clamp01(os.VolumeOpacity) * 255);

        using var upPaint = new SKPaint { IsAntialias = false, Style = SKPaintStyle.Fill, Color = new SKColor(cUp.R, cUp.G, cUp.B, alpha) };
        using var downPaint = new SKPaint { IsAntialias = false, Style = SKPaintStyle.Fill, Color = new SKColor(cDown.R, cDown.G, cDown.B, alpha) };

        for (var i = 0; i < os.Data.Count; i++)
        {
            var p = os.Data[i];
            if (p.X + halfBody < xr.Min || p.X - halfBody > xr.Max)
            {
                continue;
            }

            if (!p.Volume.HasValue || double.IsNaN(p.Volume.Value) || double.IsInfinity(p.Volume.Value) || p.Volume.Value <= 0)
            {
                continue;
            }

            var xL = PixelMapper.X(p.X - halfBody, model.XAxis, xr, pr);
            var xR = PixelMapper.X(p.X + halfBody, model.XAxis, xr, pr);
            if (!PixelMapper.IsFinite(xL) || !PixelMapper.IsFinite(xR))
            {
                continue;
            }

            var h = (float)(p.Volume.Value / maxVolume) * paneHeight;
            var rect = SKRect.Create(Math.Min(xL, xR), baseline - h, Math.Abs(xR - xL), h);
            ctx.Canvas.DrawRect(rect, p.Close >= p.Open ? upPaint : downPaint);
        }
    }
}
