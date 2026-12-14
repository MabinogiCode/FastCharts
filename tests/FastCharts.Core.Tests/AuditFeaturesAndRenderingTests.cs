using System;
using System.Collections.Generic;
using System.IO;
using FastCharts.Core;
using FastCharts.Core.Annotations;
using FastCharts.Core.Axes;
using FastCharts.Core.Helpers;
using FastCharts.Core.Interaction;
using FastCharts.Core.Interaction.Behaviors;
using FastCharts.Core.Interactivity;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using FastCharts.Core.Tests.TestHelpers;
using FastCharts.Rendering.Skia;
using SkiaSharp;
using Xunit;

namespace FastCharts.Core.Tests;

public class AuditFeaturesAndRenderingTests
{
    [Fact]
    public void SkiaChartRendererRenderIsPureAndDoesNotMutateModelVisibleRange()
    {
        using var model = new ChartModel();
        model.XAxis.VisibleRange = new FRange(5, 5);
        model.YAxis.VisibleRange = new FRange(10, 10);

        using var renderer = new SkiaChartRenderer();
        using var bmp = renderer.RenderToBitmap(model, 400, 300);

        Assert.Equal(new FRange(5, 5), model.XAxis.VisibleRange);
        Assert.Equal(new FRange(10, 10), model.YAxis.VisibleRange);
    }

    [Fact]
    public void LogarithmicAxisCustomNumberFormatterIsInvokedDuringRender()
    {
        using var model = new ChartModel();
        var logAxis = new LogarithmicAxis();
        var formatter = new CustomTestNumberFormatter();
        logAxis.NumberFormatter = formatter;
        model.ReplaceYAxis(logAxis);
        model.AddSeries(new LineSeries(new[] { new PointD(0, 1), new PointD(10, 1000) }));
        model.AutoFitDataRange();

        using var renderer = new SkiaChartRenderer();
        using var bmp = renderer.RenderToBitmap(model, 500, 350);

        Assert.True(formatter.CallCount > 0);
    }

    [Fact]
    public void ShowMinorTicksRendersAdditionalPixels()
    {
        using var model = new ChartModel();
        model.AddSeries(new LineSeries(new[] { new PointD(0, 0), new PointD(10, 10) }));
        model.XAxis.VisibleRange = new FRange(0, 10);
        model.YAxis.VisibleRange = new FRange(0, 10);

        var xAxis = (AxisBase)model.XAxis;
        var yAxis = (AxisBase)model.YAxis;

        using var renderer = new SkiaChartRenderer();
        xAxis.ShowMinorTicks = false;
        yAxis.ShowMinorTicks = false;
        var withoutMinor = ExportPngBytes(renderer, model, 500, 350);

        xAxis.ShowMinorTicks = true;
        yAxis.ShowMinorTicks = true;
        var withMinor = ExportPngBytes(renderer, model, 500, 350);

        Assert.NotEqual(withoutMinor, withMinor);
    }

    [Fact]
    public void ChartTitleRendersWhenShowTitleIsEnabled()
    {
        using var model = new ChartModel
        {
            Title = "Performance Benchmark",
            ShowTitle = false
        };
        model.AddSeries(new LineSeries(new[] { new PointD(0, 0), new PointD(10, 10) }));
        model.AutoFitDataRange();

        using var renderer = new SkiaChartRenderer();
        var hiddenTitle = ExportPngBytes(renderer, model, 500, 350);

        model.ShowTitle = true;
        var visibleTitle = ExportPngBytes(renderer, model, 500, 350);

        Assert.NotEqual(hiddenTitle, visibleTitle);
    }

    [Fact]
    public void SeriesZIndexControlsDrawOrder()
    {
        using var model = new ChartModel();
        var firstHighZ = new LineSeries(new[] { new PointD(0, 5), new PointD(10, 5) })
        {
            PaletteIndex = 0,
            StrokeThickness = 8.0,
            ZIndex = 10
        };
        var secondLowZ = new LineSeries(new[] { new PointD(0, 5), new PointD(10, 5) })
        {
            PaletteIndex = 1,
            StrokeThickness = 8.0,
            ZIndex = 1
        };

        model.AddSeries(firstHighZ);
        model.AddSeries(secondLowZ);
        model.XAxis.VisibleRange = new FRange(0, 10);
        model.YAxis.VisibleRange = new FRange(0, 10);

        var expectedColor = model.Theme.SeriesPalette[0];

        using var renderer = new SkiaChartRenderer();
        using var bmp = renderer.RenderToBitmap(model, 400, 300);

        var plot = PlotLayout.Compute(model, 400, 300);
        var midX = (int)(plot.Left + (plot.Width * 0.5));
        var midY = (int)(plot.Top + (plot.Height * 0.5));
        var center = bmp.GetPixel(midX, midY);

        Assert.True(Math.Abs(center.Red - expectedColor.R) < 10, "series with higher ZIndex must paint on top");
        Assert.True(Math.Abs(center.Green - expectedColor.G) < 10);
        Assert.True(Math.Abs(center.Blue - expectedColor.B) < 10);
    }

    [Fact]
    public void PinnedTooltipRendersOntoBitmap()
    {
        using var model = new ChartModel();
        model.AddSeries(new LineSeries(new[] { new PointD(0, 0), new PointD(10, 10) }));
        model.AutoFitDataRange();

        using var renderer = new SkiaChartRenderer();
        var baseline = ExportPngBytes(renderer, model, 500, 350);

        model.InteractionState = new InteractionState();
        model.InteractionState.PinnedTooltips.Add(new PinnedTooltip(
            new PointD(5, 5),
            new PointD(250, 175),
            "X: 5.00",
            new List<TooltipSeriesValue>
            {
                new TooltipSeriesValue { Title = "Series 1", X = 5, Y = 5, PaletteIndex = 0 }
            }));

        var withPinned = ExportPngBytes(renderer, model, 500, 350);
        Assert.NotEqual(baseline, withPinned);
    }

    [Fact]
    public void AnnotationIncludeInAutoFitExpandsAutoFitDataRange()
    {
        using var model = new ChartModel();
        model.AddSeries(new LineSeries(new[] { new PointD(0, 0), new PointD(10, 10) }));

        var excludedLine = new AnnotationLine(50.0, AnnotationOrientation.Horizontal)
        {
            IncludeInAutoFit = false
        };
        model.AddAnnotation(excludedLine);
        model.AutoFitDataRange();
        Assert.True(model.YAxis.VisibleRange.Max < 20.0);

        var includedLine = new AnnotationLine(50.0, AnnotationOrientation.Horizontal)
        {
            IncludeInAutoFit = true
        };
        model.AddAnnotation(includedLine);
        model.AutoFitDataRange();
        Assert.True(model.YAxis.VisibleRange.Max >= 50.0);
    }

    [Fact]
    public void LegendToggleBehaviorMarksEventHandledSoPanDoesNotActivate()
    {
        using var model = new ChartModel();
        var s = new LineSeries(new[] { new PointD(0, 0), new PointD(10, 10) }) { Title = "S1" };
        model.AddSeries(s);
        model.InteractionState = new InteractionState();
        model.InteractionState.LegendHits.Add(new LegendHit
        {
            SeriesReference = s,
            X = 10,
            Y = 10,
            Width = 80,
            Height = 20
        });

        var toggle = new LegendToggleBehavior();
        var pan = new PanBehavior();
        var ev = new InteractionEvent
        {
            Type = PointerEventType.Down,
            Button = PointerButton.Left,
            PixelX = 20,
            PixelY = 15
        };

        var toggled = toggle.OnEvent(model, ev);
        var panned = pan.OnEvent(model, ev);

        Assert.True(toggled);
        Assert.True(ev.Handled);
        Assert.False(panned);
        Assert.False(s.IsVisible);
    }

    [Fact]
    public void ChartLinkGroupAutoUnlinksDisposedChartModels()
    {
        var group = new ChartLinkGroup();
        var model1 = new ChartModel();
        var model2 = new ChartModel();
        model1.XAxis.VisibleRange = new FRange(0, 10);
        model2.XAxis.VisibleRange = new FRange(0, 10);

        group.Add(model1);
        group.Add(model2);
        Assert.Equal(2, group.Count);

        model2.Dispose();
        Assert.Equal(1, group.Count);

        // Changing model1 range must not throw after model2 disposal
        Action act = () => model1.XAxis.VisibleRange = new FRange(2, 8);
        Assert.Null(Record.Exception(act));
        model1.Dispose();
    }

    [Fact]
    public void DeepZoomAtLargeMagnitudeUpdatesVisibleRangeAndCache()
    {
        using var model = new ChartModel();
        model.AddSeries(new LineSeries(new[]
        {
            new PointD(1e10, 0),
            new PointD(1e10 + 1e-4, 10)
        }));

        model.XAxis.VisibleRange = new FRange(1e10, 1e10 + 1e-4);
        model.XAxis.VisibleRange = new FRange(1e10, 1e10 + 5e-5);

        Assert.Equal(1e10 + 5e-5, model.XAxis.VisibleRange.Max);
    }

    [Fact]
    public void SkiaChartRendererDispatchesCustomSeriesAndAnnotationRenderers()
    {
        using var model = new ChartModel();
        var customSeries = new CustomTestSeries();
        var customAnnotation = new CustomTestAnnotation();
        model.AddSeries(customSeries);
        model.AddAnnotation(customAnnotation);
        model.AutoFitDataRange();

        using var renderer = new SkiaChartRenderer();
        var seriesInvoked = false;
        var annotationInvoked = false;

        renderer.RegisterSeriesRenderer<CustomTestSeries>((ctx, series) =>
        {
            seriesInvoked = ReferenceEquals(series, customSeries);
            var px = ctx.DataToPixelX(5);
            var py = ctx.DataToPixelY(5);
            using var paint = new SKPaint { Color = SKColors.Magenta, IsAntialias = true };
            ctx.Canvas.DrawCircle(px, py, 10, paint);
        });

        renderer.RegisterAnnotationRenderer<CustomTestAnnotation>((ctx, annotation) =>
        {
            annotationInvoked = ReferenceEquals(annotation, customAnnotation);
        });

        using var bmp = renderer.RenderToBitmap(model, 400, 300);

        Assert.True(seriesInvoked);
        Assert.True(annotationInvoked);

        renderer.ClearCaches();
    }

    [Fact]
    public void InvertedYAxisFlipsCoordinateMappingRenderingAndInteractions()
    {
        using var model = new ChartModel();
        var yAxis = (NumericAxis)model.YAxis;

        // Draw a horizontal line at Y = 10 (near bottom on normal axis, near top on inverted axis)
        model.AddSeries(new LineSeries(new[] { new PointD(0, 10), new PointD(10, 10) })
        {
            PaletteIndex = 0,
            StrokeThickness = 6.0
        });
        model.XAxis.VisibleRange = new FRange(0, 10);
        yAxis.VisibleRange = new FRange(0, 100);

        using var renderer = new SkiaChartRenderer();
        var normalPng = ExportPngBytes(renderer, model, 400, 300);

        yAxis.IsInverted = true;
        Assert.InRange(AxisCoordinates.ToNormalized(yAxis, 0), 1.0 - 1e-12, 1.0 + 1e-12);
        Assert.InRange(AxisCoordinates.ToNormalized(yAxis, 100), 0.0 - 1e-12, 0.0 + 1e-12);
        Assert.InRange(AxisCoordinates.FromNormalized(yAxis, 0.25), 75.0 - 1e-9, 75.0 + 1e-9);

        // Rendering with warm cache must reflect inverted axis
        var invertedPng = ExportPngBytes(renderer, model, 400, 300);
        Assert.NotEqual(normalPng, invertedPng);

        // Verify PanBehavior keeps valid Min < Max and moves data in cursor direction
        var pan = new PanBehavior();
        pan.OnEvent(model, new InteractionEvent(PointerEventType.Down, PointerButton.Left, default, 200, 150, 0, 400, 300));
        pan.OnEvent(model, new InteractionEvent(PointerEventType.Move, PointerButton.Left, default, 200, 180, 0, 400, 300));
        pan.OnEvent(model, new InteractionEvent(PointerEventType.Up, PointerButton.Left, default, 200, 180, 0, 400, 300));
        Assert.True(yAxis.VisibleRange.Min < yAxis.VisibleRange.Max);
        Assert.True(yAxis.VisibleRange.Min < 0, "dragging down on an inverted Y axis (0 at top) reveals smaller values at the top");

        // Verify LogarithmicAxis inversion round-trip
        var logAxis = new LogarithmicAxis { IsInverted = true };
        logAxis.SetVisibleRange(1, 1000);
        Assert.InRange(AxisCoordinates.ToNormalized(logAxis, 1), 1.0 - 1e-9, 1.0 + 1e-9);
        Assert.InRange(AxisCoordinates.ToNormalized(logAxis, 10), (2.0 / 3.0) - 1e-9, (2.0 / 3.0) + 1e-9);
        Assert.InRange(AxisCoordinates.FromNormalized(logAxis, 2.0 / 3.0), 10.0 - 1e-6, 10.0 + 1e-6);
    }

    [Fact]
    public void LargeVolumeScatterOhlcAndBarSeriesRenderWithPixelLod()
    {
        const int count = 50_000;
        var scatterPoints = new PointD[count];
        var ohlcPoints = new OhlcPoint[count];
        var barPoints = new BarPoint[count];
        for (var i = 0; i < count; i++)
        {
            var v = 50.0 + (Math.Sin(i * 0.01) * 20.0);
            scatterPoints[i] = new PointD(i, v);
            ohlcPoints[i] = new OhlcPoint(i, v, v + 5.0, v - 5.0, v + ((i & 1) == 0 ? 2.0 : -2.0), 100.0 + (i % 50));
            barPoints[i] = new BarPoint(i, v);
        }

        using var renderer = new SkiaChartRenderer();

        using var scatterModel = new ChartModel();
        scatterModel.AddSeries(new ScatterSeries(scatterPoints));
        scatterModel.AutoFitDataRange();
        var scatterPng = ExportPngBytes(renderer, scatterModel, 600, 300);
        Assert.NotEmpty(scatterPng);

        using var ohlcModel = new ChartModel();
        ohlcModel.AddSeries(new OhlcSeries(ohlcPoints) { ShowVolume = true });
        ohlcModel.AutoFitDataRange();
        var ohlcPng = ExportPngBytes(renderer, ohlcModel, 600, 300);
        Assert.NotEmpty(ohlcPng);

        using var barModel = new ChartModel();
        barModel.AddSeries(new BarSeries(barPoints));
        barModel.AutoFitDataRange();
        var barPng = ExportPngBytes(renderer, barModel, 600, 300);
        Assert.NotEmpty(barPng);
    }

    private static byte[] ExportPngBytes(SkiaChartRenderer renderer, ChartModel model, int width, int height)
    {
        using var ms = new MemoryStream();
        renderer.ExportPng(model, ms, width, height);
        return ms.ToArray();
    }
}
