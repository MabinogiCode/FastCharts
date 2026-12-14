using System;
using FastCharts.Core.Series;
using SkiaSharp;

namespace FastCharts.Rendering.Skia.Rendering.Layers;

internal sealed class StackedBarLayer : ISeriesSubLayer
{
    public void Render(RenderContext ctx)
    {
        for (var i = 0; i < ctx.Model.Series.Count; i++)
        {
            if (ctx.Model.Series[i] is StackedBarSeries sbs)
            {
                RenderSingle(ctx, sbs);
            }
        }
    }

    public static void RenderSingle(RenderContext ctx, StackedBarSeries sbs)
    {
        if (sbs.IsEmpty || !sbs.IsVisible)
        {
            return;
        }

        var model = ctx.Model;
        var pr = ctx.PlotRect;
        var palette = model.Theme.SeriesPalette;
        var paletteCount = palette?.Count ?? 0;
        var useSecondary = sbs.YAxisIndex == 1 && model.YAxisSecondary != null && ctx.SecondaryYRange.HasValue;
        var yAxis = useSecondary ? model.YAxisSecondary! : model.YAxis;
        var xr = ctx.XRange;
        var yr = useSecondary ? ctx.SecondaryYRange!.Value : ctx.YRange;

        lock (sbs.SyncRoot)
        {
            if (sbs.IsEmpty)
            {
                return;
            }

            var groupCount = Math.Max(1, sbs.GroupCount.GetValueOrDefault(1));
            var groupIndex = Math.Max(0, Math.Min(groupCount - 1, sbs.GroupIndex.GetValueOrDefault(0)));
            const double innerGap = 0.9;
            var drawStroke = sbs.StrokeThickness > 0;
            var fillOpacity = RenderMath.Clamp01(sbs.FillOpacity);

            // Reuse a single pair of SKPaint across all bars and segments
            using var fillSeg = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill };
            using var strokeSeg = drawStroke
                ? new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = (float)sbs.StrokeThickness }
                : null;

            ctx.Canvas.Save();
            ctx.Canvas.ClipRect(pr);
            double? autoWidth = null;

            for (var i = 0; i < sbs.Data.Count; i++)
            {
                var p = sbs.Data[i];
                if (double.IsNaN(p.X) || double.IsInfinity(p.X) || p.Values == null || p.Values.Length == 0)
                {
                    continue;
                }

                double bandW;
                if (sbs.Width.HasValue)
                {
                    bandW = sbs.Width.Value;
                }
                else if (p.Width.HasValue && p.Width.Value > 0)
                {
                    bandW = p.Width.Value;
                }
                else
                {
                    autoWidth ??= sbs.GetAutoWidth();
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
                if (!PixelMapper.IsFinite(xL) || !PixelMapper.IsFinite(xR))
                {
                    continue;
                }

                var accPos = sbs.Baseline;
                var accNeg = sbs.Baseline;

                for (var seg = 0; seg < p.Values.Length; seg++)
                {
                    var v = p.Values[seg];
                    if (double.IsNaN(v) || double.IsInfinity(v))
                    {
                        continue;
                    }

                    double yStart;
                    double yEnd;
                    if (v >= 0)
                    {
                        yStart = accPos;
                        yEnd = accPos + v;
                        accPos = yEnd;
                    }
                    else
                    {
                        yStart = accNeg;
                        yEnd = accNeg + v;
                        accNeg = yEnd;
                    }

                    var y0 = PixelMapper.Y(yStart, yAxis, yr, pr);
                    var y1 = PixelMapper.Y(yEnd, yAxis, yr, pr);
                    if (!PixelMapper.IsFinite(y0) || !PixelMapper.IsFinite(y1))
                    {
                        continue;
                    }

                    var rect = SKRect.Create(Math.Min(xL, xR), Math.Min(y0, y1), Math.Abs(xR - xL), Math.Abs(y1 - y0));
                    if (rect.Width <= 0 || rect.Height <= 0)
                    {
                        continue;
                    }

                    var col = (paletteCount > 0 && palette != null) ? palette[seg % paletteCount] : model.Theme.PrimarySeriesColor;
                    var alpha = (byte)(fillOpacity * col.A);
                    fillSeg.Color = new SKColor(col.R, col.G, col.B, alpha);
                    ctx.Canvas.DrawRect(rect, fillSeg);

                    if (strokeSeg != null)
                    {
                        strokeSeg.Color = new SKColor(col.R, col.G, col.B, col.A);
                        ctx.Canvas.DrawRect(rect, strokeSeg);
                    }
                }
            }

            ctx.Canvas.Restore();
        }
    }
}
