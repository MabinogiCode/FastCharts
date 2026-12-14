using System.Globalization;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Axes;
using FastCharts.Core.Primitives;
using SkiaSharp;

namespace FastCharts.Rendering.Skia.Rendering.Layers;

internal sealed class AxesTicksLayer : IRenderLayer
{
    public void Render(RenderContext ctx)
    {
        var model = ctx.Model;
        var pr = ctx.PlotRect;
        var c = ctx.Canvas;
        var paints = ctx.Paints;
        var theme = model.Theme;

        var xBase = pr.Left;
        var yBase = pr.Bottom;
        c.DrawLine(pr.Left, yBase, pr.Right, yBase, paints.Axis);
        c.DrawLine(xBase, pr.Top, xBase, pr.Bottom, paints.Axis);

        var xr = ctx.XRange;
        var yr = ctx.YRange;
        if (xr.Size <= 0 || yr.Size <= 0 || pr.Width <= 0 || pr.Height <= 0)
        {
            return;
        }

        var tickLen = (float)theme.TickLength;
        var minorTickLen = tickLen * 0.55f;
        var font = paints.TextFont;
        font.GetFontMetrics(out var metrics);
        var halfCapHeight = (-metrics.Ascent - metrics.Descent) * 0.5f;

        // X-axis minor ticks
        var xAxisBase = model.XAxis as AxisBase;
        if ((xAxisBase?.ShowMinorTicks ?? true) && ctx.XMinorTicks.Count > 0)
        {
            for (var i = 0; i < ctx.XMinorTicks.Count; i++)
            {
                var px = PixelMapper.X(ctx.XMinorTicks[i], model.XAxis, xr, pr);
                if (PixelMapper.IsFinite(px) && px >= pr.Left && px <= pr.Right)
                {
                    c.DrawLine(px, yBase, px, yBase + minorTickLen, paints.Tick);
                }
            }
        }

        // X-axis major ticks and labels
        var xTicks = ctx.XMajorTicks;
        for (var i = 0; i < xTicks.Count; i++)
        {
            var t = xTicks[i];
            var px = PixelMapper.X(t, model.XAxis, xr, pr);
            if (!PixelMapper.IsFinite(px))
            {
                continue;
            }

            c.DrawLine(px, yBase, px, yBase + tickLen, paints.Tick);
            var lbl = FormatTickLabel(model.XAxis, t, xr);
            if (lbl == null)
            {
                continue;
            }

            var w = font.MeasureText(lbl, paints.Text);
            c.DrawText(lbl, px - (w / 2f), yBase + tickLen + 3 + font.Size, SKTextAlign.Left, font, paints.Text);
        }

        // Y-axis minor ticks (primary)
        var yAxisBase = model.YAxis as AxisBase;
        if ((yAxisBase?.ShowMinorTicks ?? true) && ctx.YMinorTicks.Count > 0)
        {
            for (var i = 0; i < ctx.YMinorTicks.Count; i++)
            {
                var py = PixelMapper.Y(ctx.YMinorTicks[i], model.YAxis, yr, pr);
                if (PixelMapper.IsFinite(py) && py >= pr.Top && py <= pr.Bottom)
                {
                    c.DrawLine(xBase - minorTickLen, py, xBase, py, paints.Tick);
                }
            }
        }

        // Y-axis major ticks and labels (primary)
        var yTicks = ctx.YMajorTicks;
        for (var i = 0; i < yTicks.Count; i++)
        {
            var t = yTicks[i];
            var py = PixelMapper.Y(t, model.YAxis, yr, pr);
            if (!PixelMapper.IsFinite(py))
            {
                continue;
            }

            c.DrawLine(xBase - tickLen, py, xBase, py, paints.Tick);
            var lbl = FormatTickLabel(model.YAxis, t, yr);
            if (lbl == null)
            {
                continue;
            }

            var w = font.MeasureText(lbl, paints.Text);
            c.DrawText(lbl, xBase - tickLen - 6 - w, py + halfCapHeight, SKTextAlign.Left, font, paints.Text);
        }

        // Y-axis ticks and labels (secondary)
        if (model.YAxisSecondary != null && ctx.SecondaryYRange.HasValue && ctx.Y2MajorTicks != null)
        {
            var y2r = ctx.SecondaryYRange.Value;
            var xR = pr.Right;
            var y2AxisBase = model.YAxisSecondary as AxisBase;

            if ((y2AxisBase?.ShowMinorTicks ?? true) && ctx.Y2MinorTicks != null)
            {
                for (var i = 0; i < ctx.Y2MinorTicks.Count; i++)
                {
                    var py = PixelMapper.Y(ctx.Y2MinorTicks[i], model.YAxisSecondary, y2r, pr);
                    if (PixelMapper.IsFinite(py) && py >= pr.Top && py <= pr.Bottom)
                    {
                        c.DrawLine(xR, py, xR + minorTickLen, py, paints.Tick);
                    }
                }
            }

            for (var i = 0; i < ctx.Y2MajorTicks.Count; i++)
            {
                var t = ctx.Y2MajorTicks[i];
                var py = PixelMapper.Y(t, model.YAxisSecondary, y2r, pr);
                if (!PixelMapper.IsFinite(py))
                {
                    continue;
                }

                c.DrawLine(xR, py, xR + tickLen, py, paints.Tick);
                var lbl = FormatTickLabel(model.YAxisSecondary, t, y2r);
                if (lbl == null)
                {
                    continue;
                }

                c.DrawText(lbl, xR + tickLen + 4, py + halfCapHeight, SKTextAlign.Left, font, paints.Text);
            }
        }

        c.DrawRect(pr, paints.Border);
    }

    private static string? FormatTickLabel(IAxis<double> axis, double value, FRange visibleRange)
    {
        if (axis is AxisBase axisBase)
        {
            return axisBase.FormatValue(value, visibleRange);
        }

        return value.ToString(axis.LabelFormat ?? "G", CultureInfo.InvariantCulture);
    }
}
