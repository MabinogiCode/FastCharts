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
            if (!PixelMapper.IsFinite(px) || px < pr.Left - 0.5f || px > pr.Right + 0.5f)
            {
                continue;
            }

            c.DrawLine(px, yBase, px, yBase + tickLen, paints.Tick);
            var lbl = FormatTickLabel(model.XAxis, t, xr);
            if (lbl == null)
            {
                continue;
            }

            DrawCenteredXLabel(c, lbl, px, yBase + tickLen + 3 + font.Size, font, paints.Text);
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
            if (!PixelMapper.IsFinite(py) || py < pr.Top - 0.5f || py > pr.Bottom + 0.5f)
            {
                continue;
            }

            c.DrawLine(xBase - tickLen, py, xBase, py, paints.Tick);
            var lbl = FormatTickLabel(model.YAxis, t, yr);
            if (lbl == null)
            {
                continue;
            }

            DrawRightAlignedLabel(c, lbl, xBase - tickLen - 6, py + halfCapHeight, font, paints.Text);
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
                if (!PixelMapper.IsFinite(py) || py < pr.Top - 0.5f || py > pr.Bottom + 0.5f)
                {
                    continue;
                }

                c.DrawLine(xR, py, xR + tickLen, py, paints.Tick);
                var lbl = FormatTickLabel(model.YAxisSecondary, t, y2r);
                if (lbl == null)
                {
                    continue;
                }

                DrawLeftAlignedLabel(c, lbl, xR + tickLen + 4, py + halfCapHeight, font, paints.Text);
            }
        }

        RenderAxisTitles(ctx, pr, font, paints.Text);

        c.DrawRect(pr, paints.Border);
    }

    private static void DrawCenteredXLabel(SKCanvas canvas, string label, float centerX, float firstBaselineY, SKFont font, SKPaint paint)
    {
        if (label.IndexOf('\n') < 0)
        {
            var w = font.MeasureText(label, paint);
            canvas.DrawText(label, centerX - (w * 0.5f), firstBaselineY, SKTextAlign.Left, font, paint);
            return;
        }

        var lines = label.Split('\n');
        var lineH = font.Size + 2f;
        for (var i = 0; i < lines.Length; i++)
        {
            var w = font.MeasureText(lines[i], paint);
            canvas.DrawText(lines[i], centerX - (w * 0.5f), firstBaselineY + (i * lineH), SKTextAlign.Left, font, paint);
        }
    }

    private static void DrawRightAlignedLabel(SKCanvas canvas, string label, float rightX, float baselineY, SKFont font, SKPaint paint)
    {
        if (label.IndexOf('\n') < 0)
        {
            var w = font.MeasureText(label, paint);
            canvas.DrawText(label, rightX - w, baselineY, SKTextAlign.Left, font, paint);
            return;
        }

        var lines = label.Split('\n');
        var lineH = font.Size + 2f;
        var startY = baselineY - ((lines.Length - 1) * lineH * 0.5f);
        for (var i = 0; i < lines.Length; i++)
        {
            var w = font.MeasureText(lines[i], paint);
            canvas.DrawText(lines[i], rightX - w, startY + (i * lineH), SKTextAlign.Left, font, paint);
        }
    }

    private static void DrawLeftAlignedLabel(SKCanvas canvas, string label, float leftX, float baselineY, SKFont font, SKPaint paint)
    {
        if (label.IndexOf('\n') < 0)
        {
            canvas.DrawText(label, leftX, baselineY, SKTextAlign.Left, font, paint);
            return;
        }

        var lines = label.Split('\n');
        var lineH = font.Size + 2f;
        var startY = baselineY - ((lines.Length - 1) * lineH * 0.5f);
        for (var i = 0; i < lines.Length; i++)
        {
            canvas.DrawText(lines[i], leftX, startY + (i * lineH), SKTextAlign.Left, font, paint);
        }
    }

    private static void RenderAxisTitles(RenderContext ctx, SKRect pr, SKFont font, SKPaint paint)
    {
        var model = ctx.Model;
        var canvas = ctx.Canvas;

        if (model.XAxis is AxisBase xBase && !string.IsNullOrWhiteSpace(xBase.Title))
        {
            var title = xBase.Title!;
            var w = font.MeasureText(title, paint);
            var x = pr.Left + ((pr.Width - w) * 0.5f);
            var y = ctx.PixelHeight - 4f;
            canvas.DrawText(title, x, y, SKTextAlign.Left, font, paint);
        }

        if (model.YAxis is AxisBase yBase && !string.IsNullOrWhiteSpace(yBase.Title))
        {
            var title = yBase.Title!;
            var w = font.MeasureText(title, paint);
            canvas.Save();
            canvas.Translate(font.Size + 2f, pr.Top + ((pr.Height + w) * 0.5f));
            canvas.RotateDegrees(-90f);
            canvas.DrawText(title, 0f, 0f, SKTextAlign.Left, font, paint);
            canvas.Restore();
        }

        if (model.YAxisSecondary is AxisBase y2Base && !string.IsNullOrWhiteSpace(y2Base.Title))
        {
            var title = y2Base.Title!;
            var w = font.MeasureText(title, paint);
            var rightEdge = pr.Right + (float)Core.Helpers.PlotLayout.SecondaryAxisLabelWidth(model, ctx.PixelWidth) + font.Size;
            canvas.Save();
            canvas.Translate(rightEdge, pr.Top + ((pr.Height - w) * 0.5f));
            canvas.RotateDegrees(90f);
            canvas.DrawText(title, 0f, 0f, SKTextAlign.Left, font, paint);
            canvas.Restore();
        }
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
