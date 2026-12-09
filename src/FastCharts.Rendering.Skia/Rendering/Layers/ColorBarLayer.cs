using System.Globalization;
using FastCharts.Core.Helpers;
using SkiaSharp;

namespace FastCharts.Rendering.Skia.Rendering.Layers;

/// <summary>
/// Draws the color bar (gradient, tick labels and optional title) right of the plot when a heatmap is shown.
/// </summary>
internal sealed class ColorBarLayer : IRenderLayer
{
    private const float Gap = 14f;
    private const float BarWidth = 14f;
    private const int TickCount = 5;

    public void Render(RenderContext ctx)
    {
        var model = ctx.Model;
        if (!PlotLayout.HasColorBar(model))
        {
            return;
        }

        var colorAxis = model.ColorAxis;
        var pr = ctx.PlotRect;
        var c = ctx.Canvas;
        var paints = ctx.Paints;
        var font = paints.TextFont;

        var bar = new SKRect(pr.Right + Gap, pr.Top, pr.Right + Gap + BarWidth, pr.Bottom);
        var steps = System.Math.Max(2, (int)bar.Height);
        using (var fill = new SKPaint { Style = SKPaintStyle.Fill, IsAntialias = false })
        {
            var stepH = bar.Height / steps;
            for (var i = 0; i < steps; i++)
            {
                var col = colorAxis.Gradient.GetColor(1.0 - ((i + 0.5) / steps));
                fill.Color = new SKColor(col.R, col.G, col.B, col.A);
                var top = bar.Top + (i * stepH);
                c.DrawRect(new SKRect(bar.Left, top, bar.Right, top + stepH + 0.5f), fill);
            }
        }

        c.DrawRect(bar, paints.Border);

        var range = colorAxis.Range;
        for (var i = 0; i < TickCount; i++)
        {
            var t = i / (double)(TickCount - 1);
            var y = bar.Bottom - (float)(t * bar.Height);
            c.DrawLine(bar.Right, y, bar.Right + 4f, y, paints.Tick);
            var label = (range.Min + (t * range.Size)).ToString("G4", CultureInfo.InvariantCulture);
            c.DrawText(label, bar.Right + 7f, y + 4f, SKTextAlign.Left, font, paints.Text);
        }

        if (!string.IsNullOrEmpty(colorAxis.Title))
        {
            c.DrawText(colorAxis.Title, bar.Left, bar.Top - 6f, SKTextAlign.Left, font, paints.Text);
        }
    }
}
