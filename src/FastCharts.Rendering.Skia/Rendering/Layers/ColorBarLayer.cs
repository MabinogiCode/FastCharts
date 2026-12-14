using System.Globalization;
using FastCharts.Core.Helpers;
using SkiaSharp;

namespace FastCharts.Rendering.Skia.Rendering.Layers;

/// <summary>
/// Draws the color bar (linear gradient shader, tick labels and optional title) right of the plot when a heatmap is shown.
/// Automatically offsets past secondary Y-axis labels so they never overlap.
/// </summary>
internal sealed class ColorBarLayer : IRenderLayer
{
    private const float BarWidth = 14f;
    private const int TickCount = 5;

    public void Render(RenderContext ctx)
    {
        var model = ctx.Model;
        if (!PlotLayout.HasColorBar(model))
        {
            return;
        }

        var pr = ctx.PlotRect;
        if (pr.Height <= 0 || pr.Width <= 0)
        {
            return;
        }

        var colorAxis = model.ColorAxis;
        var c = ctx.Canvas;
        var paints = ctx.Paints;
        var font = paints.TextFont;
        font.GetFontMetrics(out var metrics);
        var halfCapHeight = (-metrics.Ascent - metrics.Descent) * 0.5f;

        var leftOffset = (float)PlotLayout.ColorBarLeftOffset(model);
        var bar = new SKRect(pr.Right + leftOffset, pr.Top, pr.Right + leftOffset + BarWidth, pr.Bottom);

        var stops = colorAxis.Gradient.Stops;
        var skColors = new SKColor[stops.Count];
        var skPos = new float[stops.Count];
        for (var i = 0; i < stops.Count; i++)
        {
            var col = stops[i].Color;
            skColors[i] = new SKColor(col.R, col.G, col.B, col.A);
            skPos[i] = (float)stops[i].Position;
        }

        // Bottom = 0 (min), Top = 1 (max)
        using (var shader = SKShader.CreateLinearGradient(
            new SKPoint(bar.Left, bar.Bottom),
            new SKPoint(bar.Left, bar.Top),
            skColors,
            skPos,
            SKShaderTileMode.Clamp))
        using (var fill = new SKPaint { Style = SKPaintStyle.Fill, IsAntialias = false, Shader = shader })
        {
            c.DrawRect(bar, fill);
        }

        c.DrawRect(bar, paints.Border);

        var range = colorAxis.Range;
        for (var i = 0; i < TickCount; i++)
        {
            var t = i / (double)(TickCount - 1);
            var y = bar.Bottom - (float)(t * bar.Height);
            c.DrawLine(bar.Right, y, bar.Right + 4f, y, paints.Tick);
            var label = (range.Min + (t * range.Size)).ToString("G4", CultureInfo.InvariantCulture);
            c.DrawText(label, bar.Right + 7f, y + halfCapHeight, SKTextAlign.Left, font, paints.Text);
        }

        if (!string.IsNullOrEmpty(colorAxis.Title))
        {
            c.DrawText(colorAxis.Title, bar.Left, bar.Top - 6f, SKTextAlign.Left, font, paints.Text);
        }
    }
}
