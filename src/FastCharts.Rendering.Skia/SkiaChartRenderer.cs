using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using FastCharts.Core;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Axes;
using FastCharts.Core.Helpers;
using FastCharts.Core.Interaction;
using FastCharts.Core.Interaction.Behaviors;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using FastCharts.Core.Utilities;
using FastCharts.Rendering.Skia.Helpers;
using FastCharts.Rendering.Skia.Rendering;
using FastCharts.Rendering.Skia.Rendering.Layers;
using SkiaSharp;

namespace FastCharts.Rendering.Skia;

/// <summary>
/// Skia renderer for a <see cref="ChartModel"/>: draws title, grid, series, annotations,
/// axes, minor ticks, color bar, legend and interactive overlays (crosshair, tooltips, pinned tooltips)
/// onto an <c>SKCanvas</c>, and exports to bitmap, PNG and SVG.
/// Implements <see cref="IDisposable"/> to release cached native Skia geometry and images deterministically.
/// </summary>
public sealed class SkiaChartRenderer : IAsyncChartRenderer<SKCanvas>, IChartExporter, ISvgChartExporter, IDisposable
{
    private readonly GridLayer _grid = new();
    private readonly SeriesLayer _series = new();
    private readonly AnnotationLayer _annotations = new();
    private readonly AxesTicksLayer _axesTicks = new();
    private readonly ColorBarLayer _colorBar = new();
    private readonly LegendLayer _legend = new();

    private int _rendering;
    private bool _disposed;
    private SkiaPaintPack? _cachedPaints;
    private ColorRgba _cachedAxisColor;
    private ColorRgba _cachedGridColor;
    private ColorRgba _cachedLabelColor;
    private double _cachedAxisThickness;
    private double _cachedGridThickness;
    private double _cachedLabelTextSize;

    /// <summary>
    /// Registers a custom rendering callback for a user-defined <see cref="SeriesBase"/> subtype.
    /// </summary>
    public void RegisterSeriesRenderer<TSeries>(Action<SkiaRenderContext, TSeries> renderer)
        where TSeries : SeriesBase
    {
        _series.RegisterCustomRenderer(renderer);
    }

    /// <summary>
    /// Registers a custom rendering callback for a user-defined <see cref="IAnnotation"/> subtype.
    /// </summary>
    public void RegisterAnnotationRenderer<TAnnotation>(Action<SkiaRenderContext, TAnnotation> renderer)
        where TAnnotation : IAnnotation
    {
        _annotations.RegisterCustomRenderer(renderer);
    }

    /// <summary>
    /// Releases cached native paths and heatmap images while keeping the renderer usable for future frames.
    /// </summary>
    public void ClearCaches()
    {
        _series.ClearCaches();
        _cachedPaints?.Dispose();
        _cachedPaints = null;
    }

    /// <summary>
    /// Renders the chart. A renderer instance is not thread-safe: use one renderer per concurrent operation.
    /// </summary>
    public void Render(ChartModel model, SKCanvas canvas, int pixelWidth, int pixelHeight)
    {
        Render(model, canvas, pixelWidth, pixelHeight, false);
    }

    /// <summary>
    /// Renders the chart, optionally leaving the surface and plot backgrounds unpainted.
    /// </summary>
    public void Render(ChartModel model, SKCanvas canvas, int pixelWidth, int pixelHeight, bool transparentBackground)
    {
        RenderInternal(model, canvas, pixelWidth, pixelHeight, transparentBackground, isExport: false);
    }

    private void RenderInternal(ChartModel model, SKCanvas canvas, int pixelWidth, int pixelHeight, bool transparentBackground, bool isExport)
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(SkiaChartRenderer));
        }

        if (model == null)
        {
            throw new ArgumentNullException(nameof(model), "Chart model cannot be null");
        }

        if (canvas == null)
        {
            throw new ArgumentNullException(nameof(canvas), "Canvas cannot be null");
        }

        if (pixelWidth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(pixelWidth), pixelWidth, "Pixel width must be positive");
        }

        if (pixelHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(pixelHeight), pixelHeight, "Pixel height must be positive");
        }

        if (Interlocked.Exchange(ref _rendering, 1) != 0)
        {
            throw new InvalidOperationException("SkiaChartRenderer is not thread-safe: use one renderer instance per concurrent render or export.");
        }

        try
        {
            RenderCore(model, canvas, pixelWidth, pixelHeight, transparentBackground, isExport);
        }
        finally
        {
            Volatile.Write(ref _rendering, 0);
        }
    }

    private void RenderCore(ChartModel model, SKCanvas canvas, int pixelWidth, int pixelHeight, bool transparentBackground, bool isExport)
    {
        var xRange = NormalizeRangeOrThrow(model.XAxis.VisibleRange, "X-axis");
        var yRange = NormalizeRangeOrThrow(model.YAxis.VisibleRange, "Y-axis");
        FRange? secondaryYRange = null;
        if (model.YAxisSecondary != null)
        {
            secondaryYRange = TryNormalizeRange(model.YAxisSecondary.VisibleRange);
        }

        var theme = model.Theme;
        var metricsOverlay = FindMetricsOverlay(model);
        metricsOverlay?.BeginFrame();

        if (!transparentBackground)
        {
            canvas.Clear(new SKColor(theme.SurfaceBackgroundColor.R, theme.SurfaceBackgroundColor.G, theme.SurfaceBackgroundColor.B, theme.SurfaceBackgroundColor.A));
        }

        var area = PlotLayout.Compute(model, pixelWidth, pixelHeight);
        if (area.IsEmpty)
        {
            metricsOverlay?.EndFrame(model);
            return;
        }

        var left = (float)area.Left;
        var top = (float)area.Top;
        var plotW = (float)area.Width;
        var plotH = (float)area.Height;
        var plotRect = new SKRect(left, top, left + plotW, top + plotH);

        if (!isExport)
        {
            (model.XAxis as AxisBase)?.UpdateScale(plotRect.Left, plotRect.Right);
            (model.YAxis as AxisBase)?.UpdateScale(plotRect.Bottom, plotRect.Top);
            (model.YAxisSecondary as AxisBase)?.UpdateScale(plotRect.Bottom, plotRect.Top);
        }

        if (!transparentBackground)
        {
            using var bg = new SKPaint
            {
                Style = SKPaintStyle.Fill,
                Color = new SKColor(theme.PlotBackgroundColor.R, theme.PlotBackgroundColor.G, theme.PlotBackgroundColor.B, theme.PlotBackgroundColor.A)
            };
            canvas.DrawRect(plotRect, bg);
        }

        var paints = GetOrCreatePaintPack(theme);
        var ctx = new RenderContext(model, canvas, plotRect, paints, pixelWidth, pixelHeight, xRange, yRange, secondaryYRange, isExport);

        RenderTitle(ctx);
        _grid.Render(ctx);
        _series.Render(ctx);
        _annotations.Render(ctx);
        _axesTicks.Render(ctx);
        _colorBar.Render(ctx);
        _legend.Render(ctx);
        RenderOverlay(ctx);

        if (metricsOverlay != null)
        {
            metricsOverlay.EndFrame(model);
            RenderMetricsOverlay(ctx, metricsOverlay);
        }
    }

    private static FRange NormalizeRangeOrThrow(FRange range, string axisLabel)
    {
        if (ValidationHelper.IsValidRange(range))
        {
            return range;
        }

        if (DoubleUtils.IsZero(range.Min - range.Max, 0.0) && ValidationHelper.IsFinite(range.Min))
        {
            var pad = Math.Max(1.0, Math.Abs(range.Min) * 1e-6);
            return new FRange(range.Min, range.Min + pad);
        }

        throw new InvalidOperationException($"{axisLabel} visible range is invalid: [{range.Min}, {range.Max}]");
    }

    private static FRange? TryNormalizeRange(FRange range)
    {
        if (ValidationHelper.IsValidRange(range))
        {
            return range;
        }

        if (DoubleUtils.IsZero(range.Min - range.Max, 0.0) && ValidationHelper.IsFinite(range.Min))
        {
            var pad = Math.Max(1.0, Math.Abs(range.Min) * 1e-6);
            return new FRange(range.Min, range.Min + pad);
        }

        return null;
    }

    private static void RenderTitle(RenderContext ctx)
    {
        var model = ctx.Model;
        if (!PlotLayout.HasVisibleTitle(model))
        {
            return;
        }

        var title = model.Title!;
        var fontSize = Math.Max(12f, (float)model.Theme.LabelTextSize + 3f);
        using var font = new SKFont(null, fontSize) { Edging = SKFontEdging.SubpixelAntialias };
        using var paint = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Fill,
            Color = new SKColor(model.Theme.LabelColor.R, model.Theme.LabelColor.G, model.Theme.LabelColor.B, model.Theme.LabelColor.A)
        };

        var width = font.MeasureText(title, paint);
        var x = ctx.PlotRect.Left + ((ctx.PlotRect.Width - width) * 0.5f);
        var y = (float)model.PlotMargins.Top + fontSize;
        ctx.Canvas.DrawText(title, x, y, SKTextAlign.Left, font, paint);
    }

    /// <summary>
    /// Renders the chart into a new <c>SKBitmap</c> of the given pixel size. The caller owns and must dispose the bitmap.
    /// </summary>
    public SKBitmap RenderToBitmap(ChartModel model, int pixelWidth, int pixelHeight, bool transparentBackground = false)
    {
        if (model == null)
        {
            throw new ArgumentNullException(nameof(model), "Chart model cannot be null");
        }

        if (pixelWidth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(pixelWidth), pixelWidth, "Pixel width must be positive");
        }

        if (pixelHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(pixelHeight), pixelHeight, "Pixel height must be positive");
        }

        var info = new SKImageInfo(pixelWidth, pixelHeight, SKColorType.Bgra8888, SKAlphaType.Premul);
        var bmp = new SKBitmap(info);
        try
        {
            using (var canvas = new SKCanvas(bmp))
            {
                if (transparentBackground)
                {
                    canvas.Clear(SKColors.Transparent);
                }

                RenderInternal(model, canvas, pixelWidth, pixelHeight, transparentBackground, isExport: true);
                canvas.Flush();
            }

            return bmp;
        }
        catch
        {
            bmp.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Exports the chart as a scalable SVG document.
    /// </summary>
    public void ExportSvg(ChartModel model, Stream destination, int pixelWidth, int pixelHeight)
    {
        if (model == null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        if (destination == null)
        {
            throw new ArgumentNullException(nameof(destination));
        }

        if (!destination.CanWrite)
        {
            throw new ArgumentException("Destination stream must be writable", nameof(destination));
        }

        if (pixelWidth <= 0 || pixelHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(pixelWidth <= 0 ? nameof(pixelWidth) : nameof(pixelHeight), "Export dimensions must be positive");
        }

        var bounds = SKRect.Create(pixelWidth, pixelHeight);
        using (var canvas = SKSvgCanvas.Create(bounds, destination))
        {
            RenderInternal(model, canvas, pixelWidth, pixelHeight, transparentBackground: false, isExport: true);
        }

        destination.Flush();
    }

    /// <inheritdoc />
    public void ExportPng(ChartModel model, Stream destination, int pixelWidth, int pixelHeight, int quality = 100, bool transparentBackground = false)
    {
        if (model == null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        if (destination == null)
        {
            throw new ArgumentNullException(nameof(destination));
        }

        if (!destination.CanWrite)
        {
            throw new ArgumentException("Destination stream must be writable", nameof(destination));
        }

        using var bmp = RenderToBitmap(model, pixelWidth, pixelHeight, transparentBackground);
        using var img = SKImage.FromBitmap(bmp);
        using var data = img.Encode(SKEncodedImageFormat.Png, quality)
            ?? throw new InvalidOperationException("Failed to encode chart image as PNG.");
        data.SaveTo(destination);
        destination.Flush();
    }

    /// <inheritdoc />
    public async Task ExportPngAsync(ChartModel model, Stream destination, int pixelWidth, int pixelHeight, int quality = 100, bool transparentBackground = false, CancellationToken cancellationToken = default)
    {
        if (model == null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        if (destination == null)
        {
            throw new ArgumentNullException(nameof(destination));
        }

        if (!destination.CanWrite)
        {
            throw new ArgumentException("Destination stream must be writable", nameof(destination));
        }

        cancellationToken.ThrowIfCancellationRequested();

        // Render on the calling thread so ChartModel (not thread-safe) is never read concurrently
        // with UI mutations, then offload PNG encoding and stream I/O to the thread pool.
        SKData imageData;
        using (var bmp = RenderToBitmap(model, pixelWidth, pixelHeight, transparentBackground))
        {
            cancellationToken.ThrowIfCancellationRequested();
            imageData = await Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                using var img = SKImage.FromBitmap(bmp);
                return img.Encode(SKEncodedImageFormat.Png, quality)
                    ?? throw new InvalidOperationException("Failed to encode chart image as PNG.");
            }, cancellationToken).ConfigureAwait(false);
        }

        cancellationToken.ThrowIfCancellationRequested();
        using (imageData)
        {
            using var stream = imageData.AsStream();
#if NET8_0_OR_GREATER
            await stream.CopyToAsync(destination, cancellationToken).ConfigureAwait(false);
            await destination.FlushAsync(cancellationToken).ConfigureAwait(false);
#else
            cancellationToken.ThrowIfCancellationRequested();
            await stream.CopyToAsync(destination).ConfigureAwait(false);
            await destination.FlushAsync().ConfigureAwait(false);
#endif
        }
    }

    /// <summary>
    /// Asynchronous variant of <see cref="RenderToBitmap"/>.
    /// </summary>
    public async Task<SKBitmap> RenderToBitmapAsync(ChartModel model, int pixelWidth, int pixelHeight, bool transparentBackground = false, CancellationToken cancellationToken = default)
    {
        if (model == null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        cancellationToken.ThrowIfCancellationRequested();
        return await Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            return RenderToBitmap(model, pixelWidth, pixelHeight, transparentBackground);
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task RenderAsync(ChartModel model, SKCanvas canvas, int pixelWidth, int pixelHeight, CancellationToken cancellationToken = default)
    {
        if (model == null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        if (canvas == null)
        {
            throw new ArgumentNullException(nameof(canvas));
        }

        cancellationToken.ThrowIfCancellationRequested();
        await Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            Render(model, canvas, pixelWidth, pixelHeight);
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _series.Dispose();
        _cachedPaints?.Dispose();
        _cachedPaints = null;
    }

    private SkiaPaintPack GetOrCreatePaintPack(ITheme theme)
    {
        if (_cachedPaints != null &&
            _cachedAxisColor == theme.AxisColor &&
            _cachedGridColor == theme.GridColor &&
            _cachedLabelColor == theme.LabelColor &&
            DoubleUtils.AreExact(_cachedAxisThickness, theme.AxisThickness) &&
            DoubleUtils.AreExact(_cachedGridThickness, theme.GridThickness) &&
            DoubleUtils.AreExact(_cachedLabelTextSize, theme.LabelTextSize))
        {
            return _cachedPaints;
        }

        _cachedPaints?.Dispose();
        _cachedPaints = SkiaPaintPack.Create(theme);
        _cachedAxisColor = theme.AxisColor;
        _cachedGridColor = theme.GridColor;
        _cachedLabelColor = theme.LabelColor;
        _cachedAxisThickness = theme.AxisThickness;
        _cachedGridThickness = theme.GridThickness;
        _cachedLabelTextSize = theme.LabelTextSize;
        return _cachedPaints;
    }

    private static MetricsOverlayBehavior? FindMetricsOverlay(ChartModel model)
    {
        var behaviors = model.Behaviors;
        for (var i = 0; i < behaviors.Count; i++)
        {
            if (behaviors[i] is MetricsOverlayBehavior overlay)
            {
                return overlay;
            }
        }

        return null;
    }

    private static void RenderMetricsOverlay(RenderContext ctx, MetricsOverlayBehavior overlay)
    {
        var text = overlay.GetDisplayText();
        if (!overlay.IsVisible || string.IsNullOrEmpty(text))
        {
            return;
        }

        var lines = text.Split('\n');
        using var font = new SKFont(null, (float)ctx.Model.Theme.LabelTextSize);
        using var textPaint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill };
        var maxWidth = 0f;
        for (var i = 0; i < lines.Length; i++)
        {
            maxWidth = Math.Max(maxWidth, font.MeasureText(lines[i], textPaint));
        }

        const float pad = 6f;
        var lineHeight = font.Size + 3;
        var (x, y) = overlay.GetOverlayPosition(ctx.PixelWidth, ctx.PixelHeight);
        var box = SKRect.Create((float)x, (float)y, maxWidth + (pad * 2), (lineHeight * lines.Length) + (pad * 2));
        var bg = overlay.BackgroundColor;
        var alpha = (byte)(RenderMath.Clamp01(overlay.BackgroundOpacity) * bg.A);
        using (var bgPaint = new SKPaint { Style = SKPaintStyle.Fill, Color = new SKColor(bg.R, bg.G, bg.B, alpha) })
        {
            ctx.Canvas.DrawRect(box, bgPaint);
        }

        var baseline = box.Top + pad + font.Size;
        for (var i = 0; i < lines.Length; i++)
        {
            var color = lines[i].Contains("FPS") ? overlay.GetPerformanceColor() : overlay.TextColor;
            textPaint.Color = new SKColor(color.R, color.G, color.B, color.A);
            ctx.Canvas.DrawText(lines[i], box.Left + pad, baseline, SKTextAlign.Left, font, textPaint);
            baseline += lineHeight;
        }
    }

    private static void RenderOverlay(RenderContext ctx)
    {
        var model = ctx.Model;
        var pr = ctx.PlotRect;
        var st = model.InteractionState;
        if (st == null)
        {
            return;
        }

        var theme = model.Theme;
        var isDark = IsDarkTheme(theme);

        if (st.ShowSelectionRect)
        {
            var x1 = (float)st.SelX1;
            var y1 = (float)st.SelY1;
            var x2 = (float)st.SelX2;
            var y2 = (float)st.SelY2;
            using var selFill = new SKPaint { Color = new SKColor(30, 120, 220, 40), Style = SKPaintStyle.Fill, IsAntialias = true };
            using var selStroke = new SKPaint { Color = new SKColor(30, 120, 220, 160), Style = SKPaintStyle.Stroke, StrokeWidth = 1, IsAntialias = true };
            var rr = SKRect.Create(Math.Min(x1, x2), Math.Min(y1, y2), Math.Abs(x2 - x1), Math.Abs(y2 - y1));
            ctx.Canvas.Save();
            ctx.Canvas.ClipRect(pr);
            ctx.Canvas.DrawRect(rr, selFill);
            ctx.Canvas.DrawRect(rr, selStroke);
            ctx.Canvas.Restore();
        }

        if (st.ShowNearest)
        {
            var useSecondary = st.NearestYAxisIndex == 1 && model.YAxisSecondary != null && ctx.SecondaryYRange.HasValue;
            var nearestYAxis = useSecondary ? model.YAxisSecondary! : model.YAxis;
            var nearestYRange = useSecondary ? ctx.SecondaryYRange!.Value : ctx.YRange;
            var px = PixelMapper.X(st.NearestDataX, model.XAxis, ctx.XRange, pr);
            var py = PixelMapper.Y(st.NearestDataY, nearestYAxis, nearestYRange, pr);
            if (PixelMapper.IsFinite(px) && PixelMapper.IsFinite(py))
            {
                using var npStroke = new SKPaint { Color = new SKColor(255, 80, 80, 220), Style = SKPaintStyle.Stroke, StrokeWidth = 2, IsAntialias = true };
                using var npFill = new SKPaint { Color = new SKColor(255, 80, 80, 120), Style = SKPaintStyle.Fill, IsAntialias = true };
                ctx.Canvas.Save();
                ctx.Canvas.ClipRect(pr);
                ctx.Canvas.DrawCircle(px, py, 6, npFill);
                ctx.Canvas.DrawCircle(px, py, 6, npStroke);
                ctx.Canvas.Restore();
            }
        }

        // Draw pinned tooltips even when crosshair is hidden
        if (st.PinnedTooltips.Count > 0)
        {
            RenderPinnedTooltips(ctx, st.PinnedTooltips, isDark);
        }

        if (!st.ShowCrosshair)
        {
            return;
        }

        var cx = Math.Max(pr.Left, Math.Min(pr.Right, (float)st.PixelX));
        var cy = Math.Max(pr.Top, Math.Min(pr.Bottom, (float)st.PixelY));

        var crossColor = isDark
            ? new SKColor(220, 220, 220, 110)
            : new SKColor(0, 0, 0, 90);
        using (var cross = new SKPaint { Color = crossColor, Style = SKPaintStyle.Stroke, StrokeWidth = 1 })
        {
            ctx.Canvas.Save();
            ctx.Canvas.ClipRect(pr);
            ctx.Canvas.DrawLine(pr.Left, cy, pr.Right, cy, cross);
            ctx.Canvas.DrawLine(cx, pr.Top, cx, pr.Bottom, cross);
            ctx.Canvas.Restore();
        }

        DrawTooltipBox(ctx, cx, cy, st.TooltipText, st.TooltipSeries, isDark, labelPrefix: null);
    }

    private static void RenderPinnedTooltips(RenderContext ctx, List<PinnedTooltip> pinnedTooltips, bool isDark)
    {
        var pr = ctx.PlotRect;
        using var pinPaint = new SKPaint
        {
            Color = new SKColor(235, 160, 20, 230),
            Style = SKPaintStyle.Fill,
            IsAntialias = true
        };

        for (var i = 0; i < pinnedTooltips.Count; i++)
        {
            var pin = pinnedTooltips[i];
            if (!pin.IsVisible)
            {
                continue;
            }

            var px = PixelMapper.X(pin.DataPosition.X, ctx.Model.XAxis, ctx.XRange, pr);
            var py = PixelMapper.Y(pin.DataPosition.Y, ctx.Model.YAxis, ctx.YRange, pr);
            if (!PixelMapper.IsFinite(px) || !PixelMapper.IsFinite(py))
            {
                px = (float)pin.PixelPosition.X;
                py = (float)pin.PixelPosition.Y;
            }

            if (px < pr.Left || px > pr.Right || py < pr.Top || py > pr.Bottom)
            {
                continue;
            }

            ctx.Canvas.Save();
            ctx.Canvas.ClipRect(pr);
            ctx.Canvas.DrawCircle(px, py, 4f, pinPaint);
            ctx.Canvas.Restore();

            DrawTooltipBox(ctx, px, py, pin.Text, pin.SeriesValues, isDark, pin.Label);
        }
    }

    private static void DrawTooltipBox(
        RenderContext ctx,
        float anchorX,
        float anchorY,
        string? tooltipText,
        IReadOnlyList<TooltipSeriesValue>? tooltipSeries,
        bool isDark,
        string? labelPrefix)
    {
        var model = ctx.Model;
        var pr = ctx.PlotRect;
        var hasSeries = tooltipSeries != null && tooltipSeries.Count > 0;
        var lines = new List<string>();
        var firstSeriesLineIndex = 0;

        if (!string.IsNullOrEmpty(labelPrefix))
        {
            lines.Add(labelPrefix!);
            firstSeriesLineIndex++;
        }

        if (hasSeries)
        {
            if (!string.IsNullOrEmpty(tooltipText))
            {
                var nl = tooltipText!.IndexOf('\n');
                var header = nl >= 0 ? tooltipText.Substring(0, nl) : tooltipText;
                lines.Add(header);
                firstSeriesLineIndex++;
            }

            for (var i = 0; i < tooltipSeries!.Count; i++)
            {
                var v = tooltipSeries[i];
                lines.Add((v.Title ?? "?") + ": " + v.Y);
            }
        }
        else if (!string.IsNullOrEmpty(tooltipText))
        {
            var split = tooltipText!.Split('\n');
            for (var i = 0; i < split.Length; i++)
            {
                lines.Add(split[i]);
            }
        }
        else
        {
            return;
        }

        if (lines.Count == 0)
        {
            return;
        }

        var tipBgColor = isDark ? new SKColor(30, 34, 42, 235) : new SKColor(255, 255, 255, 235);
        var tipBdColor = isDark ? new SKColor(120, 130, 145, 200) : new SKColor(0, 0, 0, 120);
        var tipTxColor = isDark ? new SKColor(235, 238, 245, 255) : new SKColor(30, 30, 30, 255);

        using var tipBg = new SKPaint { Color = tipBgColor, Style = SKPaintStyle.Fill, IsAntialias = true };
        using var tipBd = new SKPaint { Color = tipBdColor, Style = SKPaintStyle.Stroke, StrokeWidth = 1, IsAntialias = true };
        using var tipTxPaint = new SKPaint { Color = tipTxColor, Style = SKPaintStyle.Fill, IsAntialias = true };
        using var swPaint = new SKPaint { Style = SKPaintStyle.Fill, IsAntialias = true };
        using var tipFont = new SKFont(null, (float)model.Theme.LabelTextSize);

        var maxW = 0f;
        for (var i = 0; i < lines.Count; i++)
        {
            var w = tipFont.MeasureText(lines[i], tipTxPaint);
            if (w > maxW)
            {
                maxW = w;
            }
        }

        var lineH = tipFont.Size + 2f;
        const float pad = 6f;
        var swatchSize = hasSeries ? tipFont.Size * 0.6f : 0f;
        var swatchGap = hasSeries ? 4f : 0f;
        var extra = hasSeries ? (swatchSize + swatchGap) : 0f;
        var boxW = maxW + (pad * 2) + extra;
        var boxH = (lineH * lines.Count) + (pad * 2);

        var bx = anchorX + 12f;
        var by = anchorY - boxH - 12f;
        if (bx + boxW > pr.Right)
        {
            bx = pr.Right - boxW - 1f;
        }

        if (bx < pr.Left)
        {
            bx = pr.Left + 1f;
        }

        if (by < pr.Top)
        {
            by = anchorY + 12f;
        }

        if (by + boxH > pr.Bottom)
        {
            by = Math.Max(pr.Top, pr.Bottom - boxH - 1f);
        }

        var rect = new SKRect(bx, by, bx + boxW, by + boxH);
        ctx.Canvas.DrawRect(rect, tipBg);
        ctx.Canvas.DrawRect(rect, tipBd);

        var palette = model.Theme.SeriesPalette;
        var ty = by + pad + tipFont.Size;
        tipFont.GetFontMetrics(out var metrics);
        var textHeight = metrics.Descent - metrics.Ascent;

        for (var i = 0; i < lines.Count; i++)
        {
            var tx = bx + pad;
            var seriesIdx = i - firstSeriesLineIndex;
            if (hasSeries && seriesIdx >= 0 && seriesIdx < tooltipSeries!.Count)
            {
                var sv = tooltipSeries[seriesIdx];
                var col = SeriesColorResolver.ResolveSeriesColor(model, sv, palette);
                swPaint.Color = new SKColor(col.R, col.G, col.B, col.A);
                var topText = ty + metrics.Ascent;
                var verticalPadding = (textHeight - swatchSize) * 0.5f;
                var swTop = topText + verticalPadding;
                var swRect = new SKRect(tx, swTop, tx + swatchSize, swTop + swatchSize);
                ctx.Canvas.DrawRect(swRect, swPaint);
                tx += swatchSize + swatchGap;
            }

            ctx.Canvas.DrawText(lines[i], tx, ty, SKTextAlign.Left, tipFont, tipTxPaint);
            ty += lineH;
        }
    }

    private static bool IsDarkTheme(ITheme theme)
    {
        var bg = theme.PlotBackgroundColor;
        var lum = ((0.2126 * bg.R) + (0.7152 * bg.G) + (0.0722 * bg.B)) / 255.0;
        return lum < 0.5;
    }
}
