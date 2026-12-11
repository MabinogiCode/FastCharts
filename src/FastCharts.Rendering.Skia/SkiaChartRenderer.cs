using FastCharts.Core;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Helpers;
using FastCharts.Core.Interaction.Behaviors;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using FastCharts.Core.Utilities;
using FastCharts.Rendering.Skia.Helpers;
using FastCharts.Rendering.Skia.Rendering;
using FastCharts.Rendering.Skia.Rendering.Layers;
using SkiaSharp;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace FastCharts.Rendering.Skia
{
    /// <summary>
    /// Skia renderer for a <see cref="FastCharts.Core.ChartModel"/>: draws grid, series, annotations,
    /// axes, legend and overlays onto an <c>SKCanvas</c>, and exports to bitmap, PNG and SVG.
    /// </summary>
    public sealed class SkiaChartRenderer : IAsyncChartRenderer<SKCanvas>, IChartExporter, ISvgChartExporter, IRenderer<SKCanvas>
    {
        private readonly GridLayer _grid = new();
        private readonly SeriesLayer _series = new();
        private readonly AnnotationLayer _annotations = new();
        private readonly AxesTicksLayer _axesTicks = new();
        private readonly ColorBarLayer _colorBar = new();
        private readonly LegendLayer _legend = new();

        private int _rendering;

        /// <summary>
        /// Renders the chart. A renderer instance and the model it draws are not thread-safe: use one
        /// renderer (and one model) per concurrent operation, including <c>*Async</c> exports.
        /// </summary>
        /// <exception cref="InvalidOperationException">Another render is already running on this renderer instance.</exception>
        public void Render(ChartModel model, SKCanvas canvas, int pixelWidth, int pixelHeight)
        {
            Render(model, canvas, pixelWidth, pixelHeight, false);
        }

        /// <summary>
        /// Renders the chart, optionally leaving the surface and plot backgrounds unpainted so that
        /// only the grid, series, axes and legend are drawn over the existing canvas content.
        /// </summary>
        /// <param name="model">Chart model to draw.</param>
        /// <param name="canvas">Target canvas.</param>
        /// <param name="pixelWidth">Target width in pixels.</param>
        /// <param name="pixelHeight">Target height in pixels.</param>
        /// <param name="transparentBackground">When true, neither the theme surface color nor the plot background is painted.</param>
        /// <exception cref="InvalidOperationException">Another render is already running on this renderer instance.</exception>
        public void Render(ChartModel model, SKCanvas canvas, int pixelWidth, int pixelHeight, bool transparentBackground)
        {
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

            if (System.Threading.Interlocked.Exchange(ref _rendering, 1) != 0)
            {
                throw new InvalidOperationException("SkiaChartRenderer is not thread-safe: use one renderer instance per concurrent render or export.");
            }

            try
            {
                RenderCore(model, canvas, pixelWidth, pixelHeight, transparentBackground);
            }
            finally
            {
                System.Threading.Volatile.Write(ref _rendering, 0);
            }
        }

        private void RenderCore(ChartModel model, SKCanvas canvas, int pixelWidth, int pixelHeight, bool transparentBackground)
        {
            var originalXRange = model.XAxis.VisibleRange;
            var originalYRange = model.YAxis.VisibleRange;
            var xRange = originalXRange;
            var yRange = originalYRange;

            if (!ValidationHelper.IsValidRange(xRange))
            {
                if (DoubleUtils.IsZero(xRange.Min - xRange.Max, 0.0) && ValidationHelper.IsFinite(xRange.Min))
                {
                    xRange = new FRange(xRange.Min, xRange.Min + 1);
                }
                else
                {
                    throw new InvalidOperationException($"X-axis visible range is invalid: [{xRange.Min}, {xRange.Max}]");
                }
            }
            if (!ValidationHelper.IsValidRange(yRange))
            {
                if (DoubleUtils.IsZero(yRange.Min - yRange.Max, 0.0) && ValidationHelper.IsFinite(yRange.Min))
                {
                    yRange = new FRange(yRange.Min, yRange.Min + 1);
                }
                else
                {
                    throw new InvalidOperationException($"Y-axis visible range is invalid: [{yRange.Min}, {yRange.Max}]");
                }
            }

            var theme = model.Theme;
            var metricsOverlay = FindMetricsOverlay(model);
            metricsOverlay?.BeginFrame();

            // Shared with interaction behaviors so hit-testing matches what is drawn
            var area = PlotLayout.Compute(model, pixelWidth, pixelHeight);
            var left = (float)area.Left;
            var top = (float)area.Top;
            var plotW = (float)area.Width;
            var plotH = (float)area.Height;
            var plotRect = new SKRect(left, top, left + plotW, top + plotH);
            if (!transparentBackground)
            {
                canvas.Clear(new SKColor(theme.SurfaceBackgroundColor.R, theme.SurfaceBackgroundColor.G, theme.SurfaceBackgroundColor.B, theme.SurfaceBackgroundColor.A));
            }

            var needsAdjustment = !DoubleUtils.AreEqual(xRange.Min, originalXRange.Min, 0.0) || !DoubleUtils.AreEqual(xRange.Max, originalXRange.Max, 0.0) ||
                                  !DoubleUtils.AreEqual(yRange.Min, originalYRange.Min, 0.0) || !DoubleUtils.AreEqual(yRange.Max, originalYRange.Max, 0.0);
            if (needsAdjustment)
            {
                model.XAxis.VisibleRange = xRange;
                model.YAxis.VisibleRange = yRange;
            }

            model.UpdateScales((int)plotW, (int)plotH);

            if (!transparentBackground)
            {
                using var bg = new SKPaint { Style = SKPaintStyle.Fill, Color = new SKColor(theme.PlotBackgroundColor.R, theme.PlotBackgroundColor.G, theme.PlotBackgroundColor.B, theme.PlotBackgroundColor.A) };
                canvas.DrawRect(plotRect, bg);
            }
            using var paints = SkiaPaintPack.Create(theme);
            var ctx = new RenderContext(model, canvas, plotRect, paints, pixelWidth, pixelHeight);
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

            if (needsAdjustment)
            {
                model.XAxis.VisibleRange = originalXRange;
                model.YAxis.VisibleRange = originalYRange;
            }
        }

        /// <summary>
        /// Renders the chart into a new <c>SKBitmap</c> of the given pixel size. The caller owns and must dispose the bitmap.
        /// </summary>
        public SKBitmap RenderToBitmap(ChartModel model, int pixelWidth, int pixelHeight, bool transparentBackground = false)
        {
            var info = new SKImageInfo(pixelWidth, pixelHeight, SKColorType.Bgra8888, SKAlphaType.Premul);
            var bmp = new SKBitmap(info);
            using (var canvas = new SKCanvas(bmp))
            {
                if (transparentBackground)
                {
                    canvas.Clear(SKColors.Transparent);
                }
                Render(model, canvas, pixelWidth, pixelHeight, transparentBackground);
                canvas.Flush();
            }
            return bmp;
        }

        /// <summary>
        /// Exports the chart as a scalable SVG document. The full render pipeline is replayed
        /// onto an SVG canvas, so output stays vector-based (no rasterization).
        /// </summary>
        /// <param name="model">Chart model to export</param>
        /// <param name="destination">Writable stream receiving the SVG document</param>
        /// <param name="pixelWidth">Nominal width (SVG viewBox)</param>
        /// <param name="pixelHeight">Nominal height (SVG viewBox)</param>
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
                Render(model, canvas, pixelWidth, pixelHeight);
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
            if (destination == null || !destination.CanWrite)
            {
                return;
            }
            using var bmp = RenderToBitmap(model, pixelWidth, pixelHeight, transparentBackground);
            using var img = SKImage.FromPixels(bmp.PeekPixels());
            using var data = img.Encode(SKEncodedImageFormat.Png, quality);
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
            var imageData = await Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                using var bmp = RenderToBitmap(model, pixelWidth, pixelHeight, transparentBackground);
                using var img = SKImage.FromPixels(bmp.PeekPixels());
                return img.Encode(SKEncodedImageFormat.Png, quality);
            }, cancellationToken).ConfigureAwait(false);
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
        /// Asynchronous variant of <c>RenderToBitmap</c>: renders on a background thread and honors cancellation.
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

        /// <summary>
        /// Draws the <see cref="MetricsOverlayBehavior"/> panel (toggled with F3, detail level F4).
        /// </summary>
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
            foreach (var line in lines)
            {
                maxWidth = Math.Max(maxWidth, font.MeasureText(line, textPaint));
            }

            const float pad = 6f;
            var lineHeight = font.Size + 3;
            var (x, y) = overlay.GetOverlayPosition(ctx.PixelWidth, ctx.PixelHeight);
            var box = SKRect.Create((float)x, (float)y, maxWidth + (pad * 2), (lineHeight * lines.Length) + (pad * 2));
            var bg = overlay.BackgroundColor;
            var alpha = (byte)(Math.Max(0, Math.Min(1, overlay.BackgroundOpacity)) * bg.A);
            using (var bgPaint = new SKPaint { Style = SKPaintStyle.Fill, Color = new SKColor(bg.R, bg.G, bg.B, alpha) })
            {
                ctx.Canvas.DrawRect(box, bgPaint);
            }

            var baseline = box.Top + pad + font.Size;
            for (var i = 0; i < lines.Length; i++)
            {
                // The line carrying the FPS is tinted by performance status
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
            var tooltipSeries = st.TooltipSeries;
            if (tooltipSeries == null)
            {
                return;
            }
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
                var nearestYAxis = (st.NearestYAxisIndex == 1 && ctx.Model.YAxisSecondary != null) ? ctx.Model.YAxisSecondary : ctx.Model.YAxis;
                var px = PixelMapper.X(st.NearestDataX, ctx.Model.XAxis, pr);
                var py = PixelMapper.Y(st.NearestDataY, nearestYAxis, pr);
                using var npStroke = new SKPaint { Color = new SKColor(255, 80, 80, 220), Style = SKPaintStyle.Stroke, StrokeWidth = 2, IsAntialias = true };
                using var npFill = new SKPaint { Color = new SKColor(255, 80, 80, 120), Style = SKPaintStyle.Fill, IsAntialias = true };
                ctx.Canvas.Save();
                ctx.Canvas.ClipRect(pr);
                ctx.Canvas.DrawCircle(px, py, 6, npFill);
                ctx.Canvas.DrawCircle(px, py, 6, npStroke);
                ctx.Canvas.Restore();
            }
            if (!st.ShowCrosshair)
            {
                return;
            }
            var cx = (float)st.PixelX;
            var cy = (float)st.PixelY;
            if (cx < pr.Left)
            {
                cx = pr.Left;
            }
            else if (cx > pr.Right)
            {
                cx = pr.Right;
            }
            if (cy < pr.Top)
            {
                cy = pr.Top;
            }
            else if (cy > pr.Bottom)
            {
                cy = pr.Bottom;
            }
            using var cross = new SKPaint { Color = new SKColor(0, 0, 0, 80), Style = SKPaintStyle.Stroke, StrokeWidth = 1 };
            using var tipBg = new SKPaint { Color = new SKColor(255, 255, 255, 230), Style = SKPaintStyle.Fill, IsAntialias = true };
            using var tipBd = new SKPaint { Color = new SKColor(0, 0, 0, 120), Style = SKPaintStyle.Stroke, StrokeWidth = 1, IsAntialias = true };
            using var tipTxPaint = new SKPaint { Color = new SKColor(30, 30, 30, 255), Style = SKPaintStyle.Fill, IsAntialias = true };
            using var tipFont = new SKFont(null, (float)model.Theme.LabelTextSize);
            var palette = model.Theme.SeriesPalette;
            ctx.Canvas.Save();
            ctx.Canvas.ClipRect(pr);
            ctx.Canvas.DrawLine(pr.Left, cy, pr.Right, cy, cross);
            ctx.Canvas.DrawLine(cx, pr.Top, cx, pr.Bottom, cross);
            ctx.Canvas.Restore();
            string[] lines;
            if (tooltipSeries.Count > 0)
            {
                var header = st.TooltipText?.Split('\n').FirstOrDefault();
                var body = tooltipSeries.Select(v => v.Title + ": " + v.Y);
                lines = (header != null ? new[] { header }.Concat(body) : body).ToArray();
            }
            else if (!string.IsNullOrEmpty(st.TooltipText))
            {
                lines = (st.TooltipText ?? string.Empty).Split('\n');
            }
            else
            {
                return;
            }
            var maxW = 0f;
            foreach (var l in lines)
            {
                var w = tipFont.MeasureText(l, tipTxPaint);
                if (w > maxW)
                {
                    maxW = w;
                }
            }
            var lineH = tipFont.Size + 2;
            var pad = 6f;
            var showSwatches = tooltipSeries.Count > 0;
            var swatchSize = showSwatches ? tipFont.Size * 0.6f : 0f;
            var swatchGap = showSwatches ? 4f : 0f;
            var extra = showSwatches ? (swatchSize + swatchGap) : 0f;
            var boxW = maxW + pad * 2 + extra;
            var boxH = lineH * lines.Length + pad * 2;
            var bx = cx + 12;
            var by = cy - boxH - 12;
            if (bx + boxW > pr.Right)
            {
                bx = pr.Right - boxW - 1;
            }
            if (by < pr.Top)
            {
                by = cy + 12;
            }
            var rect = new SKRect(bx, by, bx + boxW, by + boxH);
            ctx.Canvas.DrawRect(rect, tipBg);
            ctx.Canvas.DrawRect(rect, tipBd);
            var ty = by + pad + tipFont.Size;
            tipFont.GetFontMetrics(out var metrics);
            var textHeight = metrics.Descent - metrics.Ascent;
            for (var i = 0; i < lines.Length; i++)
            {
                var tx = bx + pad;
                if (showSwatches && i > 0 && i - 1 < tooltipSeries.Count)
                {
                    var sv = tooltipSeries[i - 1];
                    var col = SeriesColorResolver.ResolveSeriesColor(model, sv, palette);
                    using var sw = new SKPaint { Color = new SKColor(col.R, col.G, col.B, col.A), Style = SKPaintStyle.Fill, IsAntialias = true };
                    var topText = ty + metrics.Ascent;
                    var verticalPadding = (textHeight - swatchSize) * 0.5f;
                    var swTop = topText + verticalPadding;
                    var swRect = new SKRect(tx, swTop, tx + swatchSize, swTop + swatchSize);
                    ctx.Canvas.DrawRect(swRect, sw);
                    tx += swatchSize + swatchGap;
                }
                ctx.Canvas.DrawText(lines[i], tx, ty, SKTextAlign.Left, tipFont, tipTxPaint);
                ty += lineH;
            }
        }
    }
}
