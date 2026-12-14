using System;
using FastCharts.Core.Series;
using FastCharts.Rendering.Skia.Helpers;
using SkiaSharp;

namespace FastCharts.Rendering.Skia.Rendering.Layers;

internal sealed class StepLineLayer : ISeriesSubLayer
{
    public void Render(RenderContext ctx)
    {
        for (var i = 0; i < ctx.Model.Series.Count; i++)
        {
            if (ctx.Model.Series[i] is StepLineSeries sls)
            {
                RenderSingle(ctx, sls);
            }
        }
    }

    public static void RenderSingle(RenderContext ctx, StepLineSeries sls)
    {
        if (sls.IsEmpty || !sls.IsVisible)
        {
            return;
        }

        var model = ctx.Model;
        var pr = ctx.PlotRect;
        var useSecondary = sls.YAxisIndex == 1 && model.YAxisSecondary != null && ctx.SecondaryYRange.HasValue;
        var yAxis = useSecondary ? model.YAxisSecondary! : model.YAxis;
        var xr = ctx.XRange;
        var yr = useSecondary ? ctx.SecondaryYRange!.Value : ctx.YRange;

        lock (sls.SyncRoot)
        {
            if (sls.IsEmpty)
            {
                return;
            }

            var data = sls.GetRenderData(Math.Max(1, (int)pr.Width), xr);
            var c = SeriesColorResolver.ResolveSeriesColor(model, sls, model.Theme.SeriesPalette);
            using var sp = new SKPaint
            {
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = (float)sls.StrokeThickness,
                Color = new SKColor(c.R, c.G, c.B, c.A)
            };
            using var path = new SKPath();

            var started = false;
            var xPrev = 0f;
            var yPrev = 0f;

            for (var i = 0; i < data.Count; i++)
            {
                var p = data[i];
                var x = PixelMapper.X(p.X, model.XAxis, xr, pr);
                var y = PixelMapper.Y(p.Y, yAxis, yr, pr);
                if (!PixelMapper.IsFinite(x) || !PixelMapper.IsFinite(y))
                {
                    started = false;
                    continue;
                }

                if (!started)
                {
                    path.MoveTo(x, y);
                    started = true;
                }
                else
                {
                    if (sls.Mode == StepMode.Before)
                    {
                        path.LineTo(x, yPrev);
                        path.LineTo(x, y);
                    }
                    else
                    {
                        path.LineTo(xPrev, y);
                        path.LineTo(x, y);
                    }
                }

                xPrev = x;
                yPrev = y;
            }

            ctx.Canvas.Save();
            ctx.Canvas.ClipRect(pr);
            ctx.Canvas.DrawPath(path, sp);

            if (sls.ShowMarkers)
            {
                var size = Math.Max(1f, (float)sls.MarkerSize);
                var half = size * 0.5f;
                using var mp = new SKPaint
                {
                    IsAntialias = size > 3,
                    Style = SKPaintStyle.Fill,
                    StrokeWidth = (float)Math.Max(1.0, sls.StrokeThickness),
                    Color = new SKColor(c.R, c.G, c.B, c.A)
                };
                using var scratchPath = sls.MarkerShape is MarkerShape.Triangle or MarkerShape.Diamond ? new SKPath() : null;

                for (var i = 0; i < data.Count; i++)
                {
                    var x = PixelMapper.X(data[i].X, model.XAxis, xr, pr);
                    var y = PixelMapper.Y(data[i].Y, yAxis, yr, pr);
                    if (PixelMapper.IsFinite(x) && PixelMapper.IsFinite(y) && x >= pr.Left - half && x <= pr.Right + half && y >= pr.Top - half && y <= pr.Bottom + half)
                    {
                        MarkerRenderer.Draw(ctx.Canvas, sls.MarkerShape, x, y, half, mp, scratchPath);
                    }
                }
            }

            ctx.Canvas.Restore();
        }
    }
}
