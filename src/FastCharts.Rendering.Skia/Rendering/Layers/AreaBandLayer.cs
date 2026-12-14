using System;
using FastCharts.Core.Series;
using FastCharts.Rendering.Skia.Helpers;
using SkiaSharp;

namespace FastCharts.Rendering.Skia.Rendering.Layers;

internal sealed class AreaBandLayer : ISeriesSubLayer
{
    public void Render(RenderContext ctx)
    {
        var seriesList = ctx.Model.Series;
        for (var i = 0; i < seriesList.Count; i++)
        {
            if (seriesList[i] is AreaSeries area)
            {
                RenderArea(ctx, area);
            }
        }

        for (var i = 0; i < seriesList.Count; i++)
        {
            if (seriesList[i] is BandSeries bs)
            {
                RenderBand(ctx, bs);
            }
        }
    }

    public static void RenderArea(RenderContext ctx, AreaSeries area)
    {
        if (area.IsEmpty || !area.IsVisible)
        {
            return;
        }

        var model = ctx.Model;
        var pr = ctx.PlotRect;
        var useSecondary = area.YAxisIndex == 1 && model.YAxisSecondary != null && ctx.SecondaryYRange.HasValue;
        var yAxis = useSecondary ? model.YAxisSecondary! : model.YAxis;
        var xr = ctx.XRange;
        var yr = useSecondary ? ctx.SecondaryYRange!.Value : ctx.YRange;

        lock (area.SyncRoot)
        {
            if (area.IsEmpty)
            {
                return;
            }

            var data = area.GetRenderData(Math.Max(1, (int)pr.Width), xr);
            var baseY = PixelMapper.Y(area.Baseline, yAxis, yr, pr);
            if (!PixelMapper.IsFinite(baseY))
            {
                baseY = pr.Bottom;
            }

            var chosen = SeriesColorResolver.ResolveSeriesColor(model, area, model.Theme.SeriesPalette);
            var alpha = (byte)(RenderMath.Clamp01(area.FillOpacity) * chosen.A);
            using var fill = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill, Color = new SKColor(chosen.R, chosen.G, chosen.B, alpha) };
            using var fillPath = new SKPath();
            using var strokePath = area.StrokeThickness > 0 ? new SKPath() : null;

            var started = false;
            var segFirstX = 0f;
            var segLastX = 0f;

            for (var i = 0; i < data.Count; i++)
            {
                var p = data[i];
                var px = PixelMapper.X(p.X, model.XAxis, xr, pr);
                var py = PixelMapper.Y(p.Y, yAxis, yr, pr);
                if (!PixelMapper.IsFinite(px) || !PixelMapper.IsFinite(py))
                {
                    if (started)
                    {
                        fillPath.LineTo(segLastX, baseY);
                        fillPath.LineTo(segFirstX, baseY);
                        fillPath.Close();
                        started = false;
                    }

                    continue;
                }

                if (!started)
                {
                    fillPath.MoveTo(px, py);
                    strokePath?.MoveTo(px, py);
                    segFirstX = px;
                    segLastX = px;
                    started = true;
                }
                else
                {
                    fillPath.LineTo(px, py);
                    strokePath?.LineTo(px, py);
                    segLastX = px;
                }
            }

            if (started)
            {
                fillPath.LineTo(segLastX, baseY);
                fillPath.LineTo(segFirstX, baseY);
                fillPath.Close();
            }

            if (fillPath.PointCount > 0)
            {
                ctx.Canvas.Save();
                ctx.Canvas.ClipRect(pr);
                ctx.Canvas.DrawPath(fillPath, fill);

                if (strokePath != null && strokePath.PointCount > 0)
                {
                    using var stroke = new SKPaint
                    {
                        IsAntialias = true,
                        Style = SKPaintStyle.Stroke,
                        StrokeWidth = (float)area.StrokeThickness,
                        Color = new SKColor(chosen.R, chosen.G, chosen.B, chosen.A)
                    };
                    ctx.Canvas.DrawPath(strokePath, stroke);
                }

                ctx.Canvas.Restore();
            }
        }
    }

    public static void RenderBand(RenderContext ctx, BandSeries bs)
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

            var col = SeriesColorResolver.ResolveSeriesColor(model, bs, model.Theme.SeriesPalette);
            var alpha = (byte)(RenderMath.Clamp01(bs.FillOpacity) * col.A);
            using var fillPaint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill, Color = new SKColor(col.R, col.G, col.B, alpha) };
            using var bandPath = new SKPath();

            var count = bs.Data.Count;
            var segStart = 0;

            while (segStart < count)
            {
                while (segStart < count && !IsFiniteBandPoint(bs.Data[segStart]))
                {
                    segStart++;
                }

                if (segStart >= count)
                {
                    break;
                }

                var segEnd = segStart;
                while (segEnd < count && IsFiniteBandPoint(bs.Data[segEnd]))
                {
                    segEnd++;
                }

                var segLen = segEnd - segStart;
                if (segLen >= 2)
                {
                    for (var i = segStart; i < segEnd; i++)
                    {
                        var p = bs.Data[i];
                        var px = PixelMapper.X(p.X, model.XAxis, xr, pr);
                        var pyHigh = PixelMapper.Y(p.YHigh, yAxis, yr, pr);
                        if (i == segStart)
                        {
                            bandPath.MoveTo(px, pyHigh);
                        }
                        else
                        {
                            bandPath.LineTo(px, pyHigh);
                        }
                    }

                    for (var i = segEnd - 1; i >= segStart; i--)
                    {
                        var p = bs.Data[i];
                        var px = PixelMapper.X(p.X, model.XAxis, xr, pr);
                        var pyLow = PixelMapper.Y(p.YLow, yAxis, yr, pr);
                        bandPath.LineTo(px, pyLow);
                    }

                    bandPath.Close();
                }

                segStart = segEnd;
            }

            if (bandPath.PointCount > 0)
            {
                ctx.Canvas.Save();
                ctx.Canvas.ClipRect(pr);
                ctx.Canvas.DrawPath(bandPath, fillPaint);
                ctx.Canvas.Restore();
            }
        }
    }

    private static bool IsFiniteBandPoint(Core.Series.BandPoint p)
    {
        return !double.IsNaN(p.X) && !double.IsInfinity(p.X) &&
               !double.IsNaN(p.YLow) && !double.IsInfinity(p.YLow) &&
               !double.IsNaN(p.YHigh) && !double.IsInfinity(p.YHigh);
    }
}
