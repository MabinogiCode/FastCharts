using System;
using FastCharts.Core.Series;
using FastCharts.Rendering.Skia.Helpers;
using SkiaSharp;

namespace FastCharts.Rendering.Skia.Rendering.Layers;

internal sealed class ErrorBarLayer : ISeriesSubLayer
{
    public void Render(RenderContext ctx)
    {
        for (var i = 0; i < ctx.Model.Series.Count; i++)
        {
            if (ctx.Model.Series[i] is ErrorBarSeries es)
            {
                RenderSingle(ctx, es);
            }
        }
    }

    public static void RenderSingle(RenderContext ctx, ErrorBarSeries es)
    {
        if (es.IsEmpty || !es.IsVisible)
        {
            return;
        }

        var model = ctx.Model;
        var pr = ctx.PlotRect;
        var useSecondary = es.YAxisIndex == 1 && model.YAxisSecondary != null && ctx.SecondaryYRange.HasValue;
        var yAxis = useSecondary ? model.YAxisSecondary! : model.YAxis;
        var xr = ctx.XRange;
        var yr = useSecondary ? ctx.SecondaryYRange!.Value : ctx.YRange;

        lock (es.SyncRoot)
        {
            if (es.IsEmpty)
            {
                return;
            }

            var c = SeriesColorResolver.ResolveSeriesColor(model, es, model.Theme.SeriesPalette);
            using var pen = new SKPaint
            {
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = (float)Math.Max(1.0, es.StrokeThickness),
                Color = new SKColor(c.R, c.G, c.B, c.A)
            };
            var cap = es.GetCapWidth() * 0.5;

            ctx.Canvas.Save();
            ctx.Canvas.ClipRect(pr);

            for (var i = 0; i < es.Data.Count; i++)
            {
                var p = es.Data[i];
                if (double.IsNaN(p.X) || double.IsInfinity(p.X) || p.X + cap < xr.Min || p.X - cap > xr.Max)
                {
                    continue;
                }

                var neg = p.NegativeError ?? p.PositiveError;
                var xC = PixelMapper.X(p.X, model.XAxis, xr, pr);
                var yTop = PixelMapper.Y(p.Y + p.PositiveError, yAxis, yr, pr);
                var yBot = PixelMapper.Y(p.Y - neg, yAxis, yr, pr);
                var xL = PixelMapper.X(p.X - cap, model.XAxis, xr, pr);
                var xR = PixelMapper.X(p.X + cap, model.XAxis, xr, pr);

                if (!PixelMapper.IsFinite(xC) || !PixelMapper.IsFinite(yTop) || !PixelMapper.IsFinite(yBot))
                {
                    continue;
                }

                ctx.Canvas.DrawLine(xC, yTop, xC, yBot, pen);
                ctx.Canvas.DrawLine(xL, yTop, xR, yTop, pen);
                ctx.Canvas.DrawLine(xL, yBot, xR, yBot, pen);
            }

            ctx.Canvas.Restore();
        }
    }
}
