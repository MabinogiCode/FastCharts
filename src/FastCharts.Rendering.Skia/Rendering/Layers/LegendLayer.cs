using FastCharts.Core.Interaction;
using FastCharts.Core.Series;
using FastCharts.Rendering.Skia.Helpers;
using SkiaSharp;

namespace FastCharts.Rendering.Skia.Rendering.Layers;

internal sealed class LegendLayer : IRenderLayer
{
    public void Render(RenderContext ctx)
    {
        var model = ctx.Model;
        if (!model.Legend.IsVisible || model.Legend.Items.Count == 0)
        {
            // Clear stale hit areas so hidden legends cannot be clicked (interactive frames only)
            if (!ctx.IsExport)
            {
                model.InteractionState?.LegendHits.Clear();
            }

            return;
        }

        var theme = model.Theme;
        var palette = theme.SeriesPalette;
        var paints = ctx.Paints;
        var c = ctx.Canvas;
        var labelColor = new SKColor(theme.LabelColor.R, theme.LabelColor.G, theme.LabelColor.B, theme.LabelColor.A);
        var lum = ((0.2126 * labelColor.Red) + (0.7152 * labelColor.Green) + (0.0722 * labelColor.Blue)) / 255.0;
        const float padding = 6f;
        const float swatch = 12f;
        const float gap = 6f;
        var textSize = paints.TextFont.Size;
        var lineH = textSize + 4f;
        var maxText = 0f;
        var items = model.Legend.Items;

        for (var i = 0; i < items.Count; i++)
        {
            var w = paints.TextFont.MeasureText(items[i].Title ?? string.Empty, paints.Text);
            if (w > maxText)
            {
                maxText = w;
            }
        }

        var boxW = (padding * 2) + swatch + gap + maxText;
        var boxH = (padding * 2) + (lineH * items.Count);
        var bx = ctx.PixelWidth - boxW - 8f;
        var by = ctx.PlotRect.Top;
        var rect = new SKRect(bx, by, bx + boxW, by + boxH);
        var bg = lum > 0.55 ? new SKColor(20, 20, 20, 210) : new SKColor(255, 255, 255, 210);
        var bd = lum > 0.55 ? new SKColor(90, 90, 90, 230) : new SKColor(0, 0, 0, 140);

        using var bgPaint = new SKPaint { Style = SKPaintStyle.Fill, Color = bg, IsAntialias = true };
        using var bdPaint = new SKPaint { Style = SKPaintStyle.Stroke, Color = bd, StrokeWidth = 1, IsAntialias = true };
        using var swPaint = new SKPaint { Style = SKPaintStyle.Fill, IsAntialias = true };
        using var textMuted = new SKPaint { IsAntialias = true, Color = new SKColor(labelColor.Red, labelColor.Green, labelColor.Blue, (byte)(labelColor.Alpha * 0.4)) };
        using var swMuted = new SKPaint { Style = SKPaintStyle.Fill, IsAntialias = true };
        using var outline = new SKPaint { Style = SKPaintStyle.Stroke, Color = new SKColor(120, 120, 120, 160), StrokeWidth = 1, IsAntialias = true };

        c.DrawRect(rect, bgPaint);
        c.DrawRect(rect, bdPaint);

        var hits = ctx.IsExport ? null : model.InteractionState?.LegendHits;
        hits?.Clear();

        var y = by + padding + textSize;
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var col = SeriesColorResolver.ResolveSeriesColor(model, item.SeriesReference, palette);
            var visible = item.SeriesReference is SeriesBase seriesRef ? seriesRef.IsVisible : item.IsVisible;
            var sr = new SKRect(bx + padding, y - textSize + 2, bx + padding + swatch, y - textSize + 2 + swatch);

            if (visible)
            {
                swPaint.Color = new SKColor(col.R, col.G, col.B, col.A);
                c.DrawRect(sr, swPaint);
                c.DrawText(item.Title ?? string.Empty, sr.Right + gap, y, SKTextAlign.Left, paints.TextFont, paints.Text);
            }
            else
            {
                swMuted.Color = new SKColor(col.R, col.G, col.B, (byte)(col.A * 0.3));
                c.DrawRect(sr, swMuted);
                c.DrawRect(sr, outline);
                c.DrawText(item.Title ?? string.Empty, sr.Right + gap, y, SKTextAlign.Left, paints.TextFont, textMuted);
            }

            hits?.Add(new LegendHit
            {
                X = bx,
                Y = y - textSize,
                Width = boxW,
                Height = lineH,
                SeriesReference = item.SeriesReference
            });
            y += lineH;
        }
    }
}
