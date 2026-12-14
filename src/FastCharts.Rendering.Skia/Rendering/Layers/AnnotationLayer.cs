using System;
using System.Collections.Generic;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Annotations;
using FastCharts.Core.Primitives;
using SkiaSharp;

namespace FastCharts.Rendering.Skia.Rendering.Layers;

/// <summary>
/// Rendering layer for chart annotations (built-in lines/ranges and registered custom annotations).
/// </summary>
internal sealed class AnnotationLayer : IRenderLayer
{
    private readonly Dictionary<Type, Action<SkiaRenderContext, IAnnotation>> _customRenderers = new();
    private readonly List<IAnnotation> _visibleBuffer = new();

    public void RegisterCustomRenderer<TAnnotation>(Action<SkiaRenderContext, TAnnotation> renderer)
        where TAnnotation : IAnnotation
    {
        if (renderer == null)
        {
            throw new ArgumentNullException(nameof(renderer));
        }

        _customRenderers[typeof(TAnnotation)] = (ctx, a) => renderer(ctx, (TAnnotation)a);
    }

    public void Render(RenderContext ctx)
    {
        var annotations = ctx.Model.Annotations;
        if (annotations.Count == 0)
        {
            return;
        }

        _visibleBuffer.Clear();
        for (var i = 0; i < annotations.Count; i++)
        {
            if (annotations[i] != null && annotations[i].IsVisible)
            {
                _visibleBuffer.Add(annotations[i]);
            }
        }

        if (_visibleBuffer.Count == 0)
        {
            return;
        }

        _visibleBuffer.Sort((a, b) => a.ZIndex.CompareTo(b.ZIndex));

        SkiaRenderContext? publicCtx = null;
        for (var i = 0; i < _visibleBuffer.Count; i++)
        {
            var annotation = _visibleBuffer[i];
            if (_customRenderers.TryGetValue(annotation.GetType(), out var custom))
            {
                publicCtx ??= new SkiaRenderContext(ctx);
                ctx.Canvas.Save();
                ctx.Canvas.ClipRect(ctx.PlotRect);
                custom(publicCtx, annotation);
                ctx.Canvas.Restore();
                continue;
            }

            switch (annotation)
            {
                case AnnotationLine line:
                    RenderAnnotationLine(ctx, line);
                    break;
                case AnnotationRange range:
                    RenderAnnotationRange(ctx, range);
                    break;
                default:
                    break;
            }
        }
    }

    private static void RenderAnnotationLine(RenderContext ctx, AnnotationLine line)
    {
        var pr = ctx.PlotRect;
        var canvas = ctx.Canvas;

        using var pathEffect = CreateLinePathEffect(line.LineStyle);
        using var linePaint = new SKPaint
        {
            Color = new SKColor(line.Color.R, line.Color.G, line.Color.B, line.Color.A),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = (float)line.Thickness,
            IsAntialias = true,
            PathEffect = pathEffect
        };

        canvas.Save();
        canvas.ClipRect(pr);

        if (line.Orientation == AnnotationOrientation.Horizontal)
        {
            RenderHorizontalLine(ctx, line, linePaint);
        }
        else
        {
            RenderVerticalLine(ctx, line, linePaint);
        }

        canvas.Restore();
    }

    private static SKPathEffect? CreateLinePathEffect(LineStyle style)
    {
        return style switch
        {
            LineStyle.Dashed => SKPathEffect.CreateDash(new float[] { 8, 4 }, 0),
            LineStyle.Dotted => SKPathEffect.CreateDash(new float[] { 2, 2 }, 0),
            LineStyle.DashDot => SKPathEffect.CreateDash(new float[] { 8, 4, 2, 4 }, 0),
            _ => null
        };
    }

    private static void RenderHorizontalLine(RenderContext ctx, AnnotationLine line, SKPaint linePaint)
    {
        var pr = ctx.PlotRect;
        var yPixel = PixelMapper.Y(line.Value, ctx.Model.YAxis, ctx.YRange, pr);
        if (!PixelMapper.IsFinite(yPixel) || yPixel < pr.Top || yPixel > pr.Bottom)
        {
            return;
        }

        ctx.Canvas.DrawLine(pr.Left, yPixel, pr.Right, yPixel, linePaint);

        if (line.ShowLabel && !string.IsNullOrWhiteSpace(line.Title))
        {
            RenderHorizontalLineLabel(ctx, line, yPixel);
        }
    }

    private static void RenderVerticalLine(RenderContext ctx, AnnotationLine line, SKPaint linePaint)
    {
        var pr = ctx.PlotRect;
        var xPixel = PixelMapper.X(line.Value, ctx.Model.XAxis, ctx.XRange, pr);
        if (!PixelMapper.IsFinite(xPixel) || xPixel < pr.Left || xPixel > pr.Right)
        {
            return;
        }

        ctx.Canvas.DrawLine(xPixel, pr.Top, xPixel, pr.Bottom, linePaint);

        if (line.ShowLabel && !string.IsNullOrWhiteSpace(line.Title))
        {
            RenderVerticalLineLabel(ctx, line, xPixel);
        }
    }

    private static SKColor GetThemeLabelBackground(RenderContext ctx, byte alpha)
    {
        var bg = ctx.Model.Theme.PlotBackgroundColor;
        return new SKColor(bg.R, bg.G, bg.B, alpha);
    }

    private static void RenderHorizontalLineLabel(RenderContext ctx, AnnotationLine line, float yPixel)
    {
        var pr = ctx.PlotRect;
        var canvas = ctx.Canvas;
        var font = ctx.Paints.TextFont;

        using var textPaint = new SKPaint
        {
            Color = new SKColor(line.Color.R, line.Color.G, line.Color.B, line.Color.A),
            IsAntialias = true
        };
        using var backgroundPaint = new SKPaint
        {
            Color = GetThemeLabelBackground(ctx, 210),
            IsAntialias = true
        };

        var text = line.Title!;
        var textWidth = font.MeasureText(text, textPaint);
        var textHeight = font.Size;

        var labelX = line.LabelPosition switch
        {
            LabelPosition.Start => pr.Left + 5,
            LabelPosition.Middle => pr.Left + ((pr.Width - textWidth) / 2),
            LabelPosition.End => pr.Right - textWidth - 5,
            _ => pr.Right - textWidth - 5
        };

        var labelY = Math.Max(pr.Top + textHeight + 2, yPixel - 5);
        labelX = Math.Max(pr.Left + 2, Math.Min(pr.Right - textWidth - 2, labelX));

        var bgRect = new SKRect(labelX - 2, labelY - textHeight, labelX + textWidth + 2, labelY + 2);
        canvas.DrawRect(bgRect, backgroundPaint);
        canvas.DrawText(text, labelX, labelY - 2, SKTextAlign.Left, font, textPaint);
    }

    private static void RenderVerticalLineLabel(RenderContext ctx, AnnotationLine line, float xPixel)
    {
        var pr = ctx.PlotRect;
        var canvas = ctx.Canvas;
        var font = ctx.Paints.TextFont;

        using var textPaint = new SKPaint
        {
            Color = new SKColor(line.Color.R, line.Color.G, line.Color.B, line.Color.A),
            IsAntialias = true
        };
        using var backgroundPaint = new SKPaint
        {
            Color = GetThemeLabelBackground(ctx, 210),
            IsAntialias = true
        };

        var text = line.Title!;
        var textWidth = font.MeasureText(text, textPaint);
        var textHeight = font.Size;

        var labelY = line.LabelPosition switch
        {
            LabelPosition.Start => pr.Top + textHeight + 5,
            LabelPosition.Middle => pr.Top + ((pr.Height + textHeight) / 2),
            LabelPosition.End => pr.Bottom - 5,
            _ => pr.Bottom - 5
        };

        labelY = Math.Max(pr.Top + textHeight + 2, Math.Min(pr.Bottom - 2, labelY));
        var labelX = Math.Max(pr.Left + 2, Math.Min(pr.Right - textWidth - 2, xPixel + 5));

        var bgRect = new SKRect(labelX - 2, labelY - textHeight, labelX + textWidth + 2, labelY + 2);
        canvas.DrawRect(bgRect, backgroundPaint);
        canvas.DrawText(text, labelX, labelY - 2, SKTextAlign.Left, font, textPaint);
    }

    private static void RenderAnnotationRange(RenderContext ctx, AnnotationRange range)
    {
        var pr = ctx.PlotRect;
        var canvas = ctx.Canvas;

        canvas.Save();
        canvas.ClipRect(pr);

        if (range.Orientation == AnnotationOrientation.Horizontal)
        {
            RenderHorizontalRange(ctx, range);
        }
        else
        {
            RenderVerticalRange(ctx, range);
        }

        canvas.Restore();
    }

    private static void RenderHorizontalRange(RenderContext ctx, AnnotationRange range)
    {
        var pr = ctx.PlotRect;
        var startPixel = PixelMapper.Y(range.StartValue, ctx.Model.YAxis, ctx.YRange, pr);
        var endPixel = PixelMapper.Y(range.EndValue, ctx.Model.YAxis, ctx.YRange, pr);
        if (!PixelMapper.IsFinite(startPixel) || !PixelMapper.IsFinite(endPixel))
        {
            return;
        }

        var topPixel = Math.Min(startPixel, endPixel);
        var bottomPixel = Math.Max(startPixel, endPixel);
        if (bottomPixel < pr.Top || topPixel > pr.Bottom)
        {
            return;
        }

        topPixel = Math.Max(pr.Top, topPixel);
        bottomPixel = Math.Min(pr.Bottom, bottomPixel);
        var rangeRect = new SKRect(pr.Left, topPixel, pr.Right, bottomPixel);

        DrawRangeBox(ctx, range, rangeRect);

        if (!string.IsNullOrWhiteSpace(range.Title))
        {
            RenderHorizontalRangeLabel(ctx, range, rangeRect);
        }
    }

    private static void RenderVerticalRange(RenderContext ctx, AnnotationRange range)
    {
        var pr = ctx.PlotRect;
        var startPixel = PixelMapper.X(range.StartValue, ctx.Model.XAxis, ctx.XRange, pr);
        var endPixel = PixelMapper.X(range.EndValue, ctx.Model.XAxis, ctx.XRange, pr);
        if (!PixelMapper.IsFinite(startPixel) || !PixelMapper.IsFinite(endPixel))
        {
            return;
        }

        var leftPixel = Math.Min(startPixel, endPixel);
        var rightPixel = Math.Max(startPixel, endPixel);
        if (rightPixel < pr.Left || leftPixel > pr.Right)
        {
            return;
        }

        leftPixel = Math.Max(pr.Left, leftPixel);
        rightPixel = Math.Min(pr.Right, rightPixel);
        var rangeRect = new SKRect(leftPixel, pr.Top, rightPixel, pr.Bottom);

        DrawRangeBox(ctx, range, rangeRect);

        if (!string.IsNullOrWhiteSpace(range.Title))
        {
            RenderVerticalRangeLabel(ctx, range, rangeRect);
        }
    }

    private static void DrawRangeBox(RenderContext ctx, AnnotationRange range, SKRect rangeRect)
    {
        using var fillPaint = new SKPaint
        {
            Color = new SKColor(range.FillColor.R, range.FillColor.G, range.FillColor.B, range.FillColor.A),
            Style = SKPaintStyle.Fill,
            IsAntialias = true
        };
        ctx.Canvas.DrawRect(rangeRect, fillPaint);

        if (range.BorderThickness > 0)
        {
            using var borderPaint = new SKPaint
            {
                Color = new SKColor(range.BorderColor.R, range.BorderColor.G, range.BorderColor.B, range.BorderColor.A),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = (float)range.BorderThickness,
                IsAntialias = true
            };
            ctx.Canvas.DrawRect(rangeRect, borderPaint);
        }
    }

    private static void RenderHorizontalRangeLabel(RenderContext ctx, AnnotationRange range, SKRect rangeRect)
    {
        var canvas = ctx.Canvas;
        var font = ctx.Paints.TextFont;

        using var textPaint = new SKPaint
        {
            Color = new SKColor(range.BorderColor.R, range.BorderColor.G, range.BorderColor.B, 255),
            IsAntialias = true
        };
        using var backgroundPaint = new SKPaint
        {
            Color = GetThemeLabelBackground(ctx, 220),
            IsAntialias = true
        };

        var text = range.Title!;
        var textWidth = font.MeasureText(text, textPaint);
        var textHeight = font.Size;

        var labelX = range.LabelPosition switch
        {
            LabelPosition.Start => rangeRect.Left + 5,
            LabelPosition.Middle => rangeRect.Left + ((rangeRect.Width - textWidth) / 2),
            LabelPosition.End => rangeRect.Right - textWidth - 5,
            _ => rangeRect.Left + ((rangeRect.Width - textWidth) / 2)
        };

        var labelY = rangeRect.Top + textHeight + 5;
        labelX = Math.Max(rangeRect.Left + 2, Math.Min(rangeRect.Right - textWidth - 2, labelX));

        var bgRect = new SKRect(labelX - 2, labelY - textHeight, labelX + textWidth + 2, labelY + 2);
        canvas.DrawRect(bgRect, backgroundPaint);
        canvas.DrawText(text, labelX, labelY - 2, SKTextAlign.Left, font, textPaint);
    }

    private static void RenderVerticalRangeLabel(RenderContext ctx, AnnotationRange range, SKRect rangeRect)
    {
        var canvas = ctx.Canvas;
        var font = ctx.Paints.TextFont;

        using var textPaint = new SKPaint
        {
            Color = new SKColor(range.BorderColor.R, range.BorderColor.G, range.BorderColor.B, 255),
            IsAntialias = true
        };
        using var backgroundPaint = new SKPaint
        {
            Color = GetThemeLabelBackground(ctx, 220),
            IsAntialias = true
        };

        var text = range.Title!;
        var textWidth = font.MeasureText(text, textPaint);
        var textHeight = font.Size;

        var labelY = range.LabelPosition switch
        {
            LabelPosition.Start => rangeRect.Top + textHeight + 5,
            LabelPosition.Middle => rangeRect.Top + ((rangeRect.Height + textHeight) / 2),
            LabelPosition.End => rangeRect.Bottom - 5,
            _ => rangeRect.Top + ((rangeRect.Height + textHeight) / 2)
        };

        var labelX = rangeRect.Left + 5;
        labelY = Math.Max(rangeRect.Top + textHeight + 2, Math.Min(rangeRect.Bottom - 2, labelY));

        var bgRect = new SKRect(labelX - 2, labelY - textHeight, labelX + textWidth + 2, labelY + 2);
        canvas.DrawRect(bgRect, backgroundPaint);
        canvas.DrawText(text, labelX, labelY - 2, SKTextAlign.Left, font, textPaint);
    }
}
