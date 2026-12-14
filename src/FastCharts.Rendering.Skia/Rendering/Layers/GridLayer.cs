using FastCharts.Core.Axes;
using FastCharts.Core.Helpers;
using SkiaSharp;

namespace FastCharts.Rendering.Skia.Rendering.Layers;

internal sealed class GridLayer : IRenderLayer
{
    public void Render(RenderContext ctx)
    {
        var model = ctx.Model;
        var xr = ctx.XRange;
        var yr = ctx.YRange;
        var pr = ctx.PlotRect;
        if (xr.Size <= 0 || yr.Size <= 0 || pr.Width <= 0 || pr.Height <= 0)
        {
            return;
        }

        var xAxisBase = model.XAxis as AxisBase;
        var yAxisBase = model.YAxis as AxisBase;
        var showMinorGridX = xAxisBase?.ShowMinorGrid ?? true;
        var showMinorGridY = yAxisBase?.ShowMinorGrid ?? true;
        var showMinorTicksX = xAxisBase?.ShowMinorTicks ?? true;
        var showMinorTicksY = yAxisBase?.ShowMinorTicks ?? true;

        var xDataPerPx = xr.Size / System.Math.Max(1.0, pr.Width);
        var yDataPerPx = yr.Size / System.Math.Max(1.0, pr.Height);
        var xMaj = model.XAxis.Ticker.GetTicks(xr, 80.0 * xDataPerPx);
        var yMaj = model.YAxis.Ticker.GetTicks(yr, 50.0 * yDataPerPx);
        var xMin = (showMinorGridX || showMinorTicksX) ? model.XAxis.Ticker.GetMinorTicks(xr, xMaj) : System.Array.Empty<double>();
        var yMin = (showMinorGridY || showMinorTicksY) ? model.YAxis.Ticker.GetMinorTicks(yr, yMaj) : System.Array.Empty<double>();

        // Share computed ticks with AxesTicksLayer to avoid generating ticks twice per frame
        ctx.XMajorTicks = xMaj;
        ctx.YMajorTicks = yMaj;
        ctx.XMinorTicks = xMin;
        ctx.YMinorTicks = yMin;

        if (model.YAxisSecondary != null && ctx.SecondaryYRange.HasValue && ValidationHelper.IsValidRange(ctx.SecondaryYRange.Value))
        {
            var y2r = ctx.SecondaryYRange.Value;
            var y2Maj = model.YAxisSecondary.Ticker.GetTicks(y2r, 50.0 * (y2r.Size / System.Math.Max(1.0, pr.Height)));
            ctx.Y2MajorTicks = y2Maj;
            var y2Base = model.YAxisSecondary as AxisBase;
            ctx.Y2MinorTicks = (y2Base?.ShowMinorTicks ?? true)
                ? model.YAxisSecondary.Ticker.GetMinorTicks(y2r, y2Maj)
                : System.Array.Empty<double>();
        }

        var c = ctx.Canvas;
        c.Save();
        c.ClipRect(pr);

        if (showMinorGridX && xMin.Count > 0)
        {
            var opacityX = RenderMath.Clamp01(xAxisBase?.MinorGridOpacity ?? 0.4);
            var minorAlphaX = (byte)(model.Theme.GridColor.A * opacityX);
            using var minorPaintX = new SKPaint
            {
                Color = new SKColor(model.Theme.GridColor.R, model.Theme.GridColor.G, model.Theme.GridColor.B, minorAlphaX),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = (float)model.Theme.GridThickness,
                IsAntialias = false
            };

            for (var i = 0; i < xMin.Count; i++)
            {
                var px = PixelMapper.X(xMin[i], model.XAxis, xr, pr);
                if (PixelMapper.IsFinite(px))
                {
                    c.DrawLine(px, pr.Top, px, pr.Bottom, minorPaintX);
                }
            }
        }

        if (showMinorGridY && yMin.Count > 0)
        {
            var opacityY = RenderMath.Clamp01(yAxisBase?.MinorGridOpacity ?? 0.4);
            var minorAlphaY = (byte)(model.Theme.GridColor.A * opacityY);
            using var minorPaintY = new SKPaint
            {
                Color = new SKColor(model.Theme.GridColor.R, model.Theme.GridColor.G, model.Theme.GridColor.B, minorAlphaY),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = (float)model.Theme.GridThickness,
                IsAntialias = false
            };

            for (var i = 0; i < yMin.Count; i++)
            {
                var py = PixelMapper.Y(yMin[i], model.YAxis, yr, pr);
                if (PixelMapper.IsFinite(py))
                {
                    c.DrawLine(pr.Left, py, pr.Right, py, minorPaintY);
                }
            }
        }

        for (var i = 0; i < xMaj.Count; i++)
        {
            var px = PixelMapper.X(xMaj[i], model.XAxis, xr, pr);
            if (PixelMapper.IsFinite(px))
            {
                c.DrawLine(px, pr.Top, px, pr.Bottom, ctx.Paints.Grid);
            }
        }

        for (var i = 0; i < yMaj.Count; i++)
        {
            var py = PixelMapper.Y(yMaj[i], model.YAxis, yr, pr);
            if (PixelMapper.IsFinite(py))
            {
                c.DrawLine(pr.Left, py, pr.Right, py, ctx.Paints.Grid);
            }
        }

        c.Restore();
    }
}
