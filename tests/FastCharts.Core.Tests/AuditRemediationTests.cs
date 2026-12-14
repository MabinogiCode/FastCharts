using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FastCharts.Core.Axes;
using FastCharts.Core.Axes.Ticks;
using FastCharts.Core.Colors;
using FastCharts.Core.DataBinding;
using FastCharts.Core.DataBinding.Series;
using FastCharts.Core.Formatting;
using FastCharts.Core.Helpers;
using FastCharts.Core.Interaction;
using FastCharts.Core.Interaction.Behaviors;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using FastCharts.Core.Tests.DataBinding;
using FastCharts.Rendering.Skia;
using FastCharts.Rendering.Skia.Extensions;
using SkiaSharp;
using Xunit;

namespace FastCharts.Core.Tests;

public class AuditRemediationTests
{
    [Fact]
    public void ExtremeWheelZoomOutAndInOnLogAndLinearAxesNeverOverflowsOrCollapses()
    {
        using var logModel = new ChartModel();
        logModel.SetXAxisLogarithmic(10.0);
        logModel.SetYAxisLogarithmic(10.0);
        logModel.XAxis.SetVisibleRange(1.0, 1000.0);
        logModel.YAxis.SetVisibleRange(1.0, 1000.0);

        var wheel = new ZoomWheelBehavior { Step = 2.0 };
        for (var i = 0; i < 600; i++)
        {
            wheel.OnEvent(logModel, new InteractionEvent(PointerEventType.Wheel, PointerButton.None, new PointerModifiers(), 300, 200, -1, 600, 400));
        }

        Assert.True(ValidationHelper.IsValidRange(logModel.XAxis.VisibleRange));
        Assert.True(ValidationHelper.IsValidRange(logModel.YAxis.VisibleRange));
        Assert.True(logModel.XAxis.VisibleRange.Min >= LogarithmicAxis.MinPositiveValue);

        for (var i = 0; i < 1500; i++)
        {
            wheel.OnEvent(logModel, new InteractionEvent(PointerEventType.Wheel, PointerButton.None, new PointerModifiers(), 300, 200, 1, 600, 400));
        }

        var zoomedInX = logModel.XAxis.VisibleRange;
        Assert.True(ValidationHelper.IsValidRange(zoomedInX));

        wheel.OnEvent(logModel, new InteractionEvent(PointerEventType.Wheel, PointerButton.None, new PointerModifiers(), 300, 200, -1, 600, 400));
        Assert.True(logModel.XAxis.VisibleRange.Size > zoomedInX.Size);

        using var linearModel = new ChartModel();
        linearModel.XAxis.SetVisibleRange(0.0, 100.0);
        linearModel.YAxis.SetVisibleRange(0.0, 100.0);
        for (var i = 0; i < 400; i++)
        {
            wheel.OnEvent(linearModel, new InteractionEvent(PointerEventType.Wheel, PointerButton.None, new PointerModifiers(), 300, 200, 1, 600, 400));
        }

        var linZoomedIn = linearModel.XAxis.VisibleRange;
        Assert.True(ValidationHelper.IsValidRange(linZoomedIn));
        wheel.OnEvent(linearModel, new InteractionEvent(PointerEventType.Wheel, PointerButton.None, new PointerModifiers(), 300, 200, -1, 600, 400));
        Assert.True(linearModel.XAxis.VisibleRange.Size > linZoomedIn.Size);
    }

    [Fact]
    public async Task ExportDoesNotCorruptInteractiveLegendHits()
    {
        using var model = new ChartModel();
        model.InteractionState = new InteractionState();
        model.AddSeries(new LineSeries(new[] { new PointD(0, 0), new PointD(10, 10) }) { Title = "Alpha" });

        using var renderer = new SkiaChartRenderer();
        using var interactiveBmp = new SKBitmap(600, 400);
        using var canvas = new SKCanvas(interactiveBmp);
        renderer.Render(model, canvas, 600, 400);

        Assert.Single(model.InteractionState.LegendHits);
        var originalX = model.InteractionState.LegendHits[0].X;

        using var pngStream = new MemoryStream();
        await renderer.ExportPngAsync(model, pngStream, 1920, 1080);

        Assert.Single(model.InteractionState.LegendHits);
        Assert.Equal(originalX, model.InteractionState.LegendHits[0].X);
        Assert.True(pngStream.Length > 100);
    }

    [Fact]
    public void NumericAxisDefaultFormatterKeepsDistinctLabelsOnZoomedAndSmallRanges()
    {
        var axis = new NumericAxis();

        var smallRange = new FRange(0.0001, 0.0005);
        var smallLabels = new[] { 0.0001, 0.0002, 0.0003, 0.0004, 0.0005 }
            .Select(v => axis.FormatValue(v, smallRange))
            .ToArray();
        Assert.Equal(5, smallLabels.Distinct().Count());
        Assert.DoesNotContain("0", smallLabels);

        var zoomedLargeRange = new FRange(1230, 1245);
        var zoomedLargeLabels = new[] { 1230.0, 1235.0, 1240.0, 1245.0 }
            .Select(v => axis.FormatValue(v, zoomedLargeRange))
            .ToArray();
        Assert.Equal(4, zoomedLargeLabels.Distinct().Count());

        var zoomedFractionRange = new FRange(100.001, 100.005);
        var zoomedFractionLabels = new[] { 100.001, 100.002, 100.003, 100.004, 100.005 }
            .Select(v => axis.FormatValue(v, zoomedFractionRange))
            .ToArray();
        Assert.Equal(5, zoomedFractionLabels.Distinct().Count());
    }

    [Fact]
    public void MultilineDateAxisLabelsAndAxisTitlesRenderCleanly()
    {
        using var model = new ChartModel();
        var xAxis = new DateTimeAxis { Title = "Timestamp" };
        var start = new DateTime(2025, 6, 1, 0, 0, 0);
        xAxis.SetVisibleRange(start, start.AddHours(12));
        model.ReplaceXAxis(xAxis);
        ((AxisBase)model.YAxis).Title = "Voltage (V)";
        model.AddSeries(new LineSeries(new[]
        {
            new PointD(start.ToOADate(), 1.0),
            new PointD(start.AddHours(12).ToOADate(), 5.0)
        }));
        xAxis.SetVisibleRange(start, start.AddHours(12));

        var plotWithTitles = PlotLayout.Compute(model, 600, 400);
        ((AxisBase)model.XAxis).Title = null;
        ((AxisBase)model.YAxis).Title = null;
        var plotWithoutTitles = PlotLayout.Compute(model, 600, 400);

        Assert.True(plotWithTitles.Left > plotWithoutTitles.Left);
        Assert.True(plotWithTitles.Height < plotWithoutTitles.Height);

        ((AxisBase)model.XAxis).Title = "Timestamp";
        ((AxisBase)model.YAxis).Title = "Voltage (V)";
        using var renderer = new SkiaChartRenderer();
        using var bmp = renderer.RenderToBitmap(model, 600, 400);
        Assert.Equal(600, bmp.Width);
        Assert.Equal(400, bmp.Height);
    }

    [Fact]
    public void SeriesDataBinderRefreshThrottleFiresDuringContinuousStream()
    {
        var previous = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(null);
        var refreshes = 0;
        var errors = new ConcurrentQueue<Exception>();
        var item = new ObservableSensorReading
        {
            Time = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            Temperature = 0.0
        };
        var collection = new ObservableCollection<ObservableSensorReading> { item };
        try
        {
            using var binder = new SeriesDataBinder(_ => Interlocked.Increment(ref refreshes), () => 0)
            {
                XPath = nameof(ObservableSensorReading.Time),
                YPath = nameof(ObservableSensorReading.Temperature),
                ItemsSource = collection
            };
            binder.BindingError += (_, ex) => errors.Enqueue(ex);

            // Reset counter after the initial synchronous bind, then enable a 40ms throttle
            Interlocked.Exchange(ref refreshes, 0);
            binder.RefreshThrottle = TimeSpan.FromMilliseconds(40);

            // Emit continuous PropertyChanged events faster than the throttle interval (10ms < 40ms)
            // without structurally mutating the collection concurrently with background enumeration.
            var sw = Stopwatch.StartNew();
            var step = 0;
            while (Volatile.Read(ref refreshes) < 2 && sw.Elapsed < TimeSpan.FromSeconds(3))
            {
                item.Temperature = ++step;
                Thread.Sleep(10);
            }

            Assert.Empty(errors);
            var midCount = Volatile.Read(ref refreshes);
            Assert.True(midCount >= 2, $"Expected throttle to fire during continuous stream, got {midCount}");
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }
    }

    [Fact]
    public void LogarithmicAxisRemainsValidAcrossAutoFitClearPanAndTooltip()
    {
        using var model = new ChartModel();
        model.SetXAxisLogarithmic(10.0);
        model.SetYAxisLogarithmic(10.0);

        model.AddSeries(new LineSeries(new[]
        {
            new PointD(0.0, 0.0),
            new PointD(10.0, 10.0),
            new PointD(1000.0, 1000.0),
            new PointD(1_000_000.0, 10_000.0)
        }) { Title = "LogCurve" });

        Assert.True(model.XAxis.VisibleRange.Min > 0);
        Assert.True(model.YAxis.VisibleRange.Min > 0);
        Assert.NotEmpty(model.XAxis.Ticker.GetTicks(model.XAxis.VisibleRange, 1.0));
        Assert.NotEmpty(model.YAxis.Ticker.GetTicks(model.YAxis.VisibleRange, 1.0));

        // Pan negative delta must keep range strictly positive
        model.Pan(-5000.0, -5000.0);
        Assert.True(model.XAxis.VisibleRange.Min > 0);
        Assert.True(model.YAxis.VisibleRange.Min > 0);

        // MultiSeriesTooltipBehavior on log axis must use normalized tolerance (not 1% of 1e6 = 10000!)
        model.XAxis.SetVisibleRange(1.0, 1_000_000.0);
        model.InteractionState = new InteractionState { DataX = 10.0, DataY = 10.0 };
        var tooltip = new MultiSeriesTooltipBehavior { XSnapToleranceFraction = 0.02 };
        tooltip.OnEvent(model, new InteractionEvent(PointerEventType.Move, PointerButton.None, new PointerModifiers(), 100, 100, 0, 600, 400));
        Assert.All(model.InteractionState.TooltipSeries, item => Assert.InRange(item.X, 5.0, 20.0));

        // ClearSeries must keep log axis positive
        model.ClearSeries();
        Assert.True(model.XAxis.VisibleRange.Min > 0);
        Assert.True(model.YAxis.VisibleRange.Min > 0);
    }

    [Fact]
    public void StreamingLineSeriesUnsortedInitialDataAndInheritedAddPointHonorWindow()
    {
        var baseTime = new DateTime(2025, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var unsorted = new[]
        {
            new PointD(baseTime.AddSeconds(30).ToOADate(), 30),
            new PointD(baseTime.AddSeconds(5).ToOADate(), 5),
            new PointD(baseTime.AddSeconds(25).ToOADate(), 25),
            new PointD(baseTime.AddSeconds(1).ToOADate(), 1)
        };

        var streaming = new StreamingLineSeries(unsorted, maxPointCount: 10, rollingWindow: TimeSpan.FromSeconds(10));
        Assert.Equal(2, streaming.PointCount);
        Assert.All(streaming.Data, p => Assert.True(p.Y >= 20));

        // Inherited LineSeries.AddPoint must enforce MaxPointCount
        streaming.MaxPointCount = 3;
        LineSeries asBase = streaming;
        for (var i = 0; i < 10; i++)
        {
            asBase.AddPoint(new PointD(baseTime.AddSeconds(31 + i).ToOADate(), 31 + i));
        }

        Assert.Equal(3, streaming.PointCount);
    }

    [Fact]
    public void ExplicitSeriesColorLineStyleAndMutationNotificationsWorkEndToEnd()
    {
        using var model = new ChartModel();
        var invalidations = 0;
        model.Invalidated += (_, _) => invalidations++;

        var explicitRed = new ColorRgba(240, 20, 30, 255);
        var line = new LineSeries(new[] { new PointD(0, 50), new PointD(10, 50) })
        {
            Title = "Initial",
            Color = explicitRed,
            LineStyle = LineStyle.Dashed,
            StrokeThickness = 4.0
        };
        model.AddSeries(line);
        model.XAxis.VisibleRange = new FRange(0, 10);
        model.YAxis.VisibleRange = new FRange(0, 100);

        invalidations = 0;
        line.Title = "Renamed";
        Assert.Equal("Renamed", model.Legend.FindBySeries(line)?.Title);
        Assert.True(invalidations >= 1);

        invalidations = 0;
        ((AxisBase)model.XAxis).LabelFormat = "F2";
        model.Legend.IsVisible = false;
        model.ColorAxis.IsVisible = false;
        Assert.Equal(3, invalidations);

        // Direct in-place mutation through LineSeries.Data must invalidate DataVersion and geometry cache
        var versionBefore = line.DataVersion;
        line.Data[1] = new PointD(10, 80);
        Assert.True(line.DataVersion > versionBefore);

        using var renderer = new SkiaChartRenderer();
        using var bmp = renderer.RenderToBitmap(model, 400, 300);
        var foundRedPixel = false;
        for (var y = 0; y < bmp.Height && !foundRedPixel; y++)
        {
            for (var x = 0; x < bmp.Width; x++)
            {
                var px = bmp.GetPixel(x, y);
                if (px.Red > 220 && px.Green < 40 && px.Blue < 50)
                {
                    foundRedPixel = true;
                    break;
                }
            }
        }

        Assert.True(foundRedPixel, "Expected explicit SeriesBase.Color red pixels to be rendered");
    }

    [Fact]
    public void LineSeriesViewportSlicingWorksEvenWhenAutoResamplingIsDisabled()
    {
        var points = Enumerable.Range(0, 20_000).Select(i => new PointD(i, Math.Sin(i * 0.01))).ToList();
        var series = new LineSeries(points) { EnableAutoResampling = false };

        var visible = series.GetRenderData(800, new FRange(5000, 5100));
        Assert.InRange(visible.Count, 101, 105);
    }

    [Fact]
    public void ScatterRasterAndExtremeZoomLinePreserveBoundaryPointAndExactSlope()
    {
        // Boundary point at exact (xr.Max, yr.Min) in ScatterLayer raster mode (> 4096 points)
        using var scatterModel = new ChartModel();
        var pts = new List<PointD>(5000);
        for (var i = 0; i < 4999; i++)
        {
            pts.Add(new PointD(10 + (i * 0.001), 50));
        }

        pts.Add(new PointD(100, 0)); // Exact right-bottom corner of [0, 100] x [0, 100]
        scatterModel.AddSeries(new ScatterSeries(pts)
        {
            Color = new ColorRgba(255, 0, 0, 255),
            MarkerSize = 4
        });
        scatterModel.XAxis.VisibleRange = new FRange(0, 100);
        scatterModel.YAxis.VisibleRange = new FRange(0, 100);
        scatterModel.Legend.IsVisible = false;

        using var renderer = new SkiaChartRenderer();
        using var scatterBmp = renderer.RenderToBitmap(scatterModel, 400, 300);
        var plot = PlotLayout.Compute(scatterModel, 400, 300);
        var cornerFound = false;
        for (var dx = -3; dx <= 1 && !cornerFound; dx++)
        {
            for (var dy = -3; dy <= 1; dy++)
            {
                var px = scatterBmp.GetPixel((int)plot.Right + dx, (int)plot.Bottom + dy);
                if (px.Red > 200 && px.Green < 30 && px.Blue < 30)
                {
                    cornerFound = true;
                    break;
                }
            }
        }

        Assert.True(cornerFound, "Point at exact (xr.Max, yr.Min) must not be dropped by ScatterLayer pixel rasterizer");

        // Extreme zoom segment slope preservation: line from (0, 0) to (1e9, 1e7) has y = 0.01 * x -> at x = 100, y = 1 (not 100!)
        using var lineModel = new ChartModel();
        lineModel.AddSeries(new LineSeries(new[] { new PointD(0, 0), new PointD(1e9, 1e7) })
        {
            Color = new ColorRgba(0, 0, 255, 255),
            StrokeThickness = 3.0,
            EnableAutoResampling = false
        });
        lineModel.XAxis.VisibleRange = new FRange(0, 100);
        lineModel.YAxis.VisibleRange = new FRange(0, 100);
        lineModel.Legend.IsVisible = false;

        using var lineBmp = renderer.RenderToBitmap(lineModel, 400, 300);
        var lPlot = PlotLayout.Compute(lineModel, 400, 300);
        // Near top-right (x=90, y=90 -> wrong slope=1): must NOT have blue line
        var wrongSlopePx = lineBmp.GetPixel((int)(lPlot.Left + (0.9 * lPlot.Width)), (int)(lPlot.Bottom - (0.9 * lPlot.Height)));
        Assert.False(wrongSlopePx.Blue > 200 && wrongSlopePx.Red < 40, "Extreme zoom line slope must not be distorted toward diagonal");
        // Near bottom-right (x=90, y=0.9 -> true slope=0.01): MUST have blue line
        var trueSlopeFound = false;
        var testX = (int)(lPlot.Left + (0.9 * lPlot.Width));
        var expectedY = (int)(lPlot.Bottom - (0.009 * lPlot.Height));
        for (var dy = -3; dy <= 3; dy++)
        {
            var px = lineBmp.GetPixel(testX, expectedY + dy);
            if (px.Blue > 180 && px.Red < 80)
            {
                trueSlopeFound = true;
                break;
            }
        }

        Assert.True(trueSlopeFound, "Expected clipped line to follow exact slope y = 0.01 * x");
    }

    [Fact]
    public void CrosshairRespectsLockedTooltipAndFormatsDateAndCategoryAxes()
    {
        using var model = new ChartModel();
        var catAxis = new CategoryAxis(new[] { "Jan", "Feb", "Mar" });
        model.ReplaceXAxis(catAxis);
        model.AddSeries(new LineSeries(new[] { new PointD(0, 10), new PointD(1, 20), new PointD(2, 30) }) { Title = "Sales" });
        model.InteractionState = new InteractionState { DataX = 1.0, DataY = 20.0 };

        var cross = new CrosshairBehavior();
        var multi = new MultiSeriesTooltipBehavior { XSnapToleranceFraction = 0.2 };

        cross.OnEvent(model, new InteractionEvent(PointerEventType.Move, PointerButton.None, new PointerModifiers(), 150, 100, 0, 300, 200));
        multi.OnEvent(model, new InteractionEvent(PointerEventType.Move, PointerButton.None, new PointerModifiers(), 150, 100, 0, 300, 200));
        Assert.Contains("Feb", model.InteractionState.TooltipText);

        // Lock tooltip via click
        multi.OnEvent(model, new InteractionEvent(PointerEventType.Down, PointerButton.Left, new PointerModifiers(), 150, 100, 0, 300, 200));
        multi.OnEvent(model, new InteractionEvent(PointerEventType.Up, PointerButton.Left, new PointerModifiers(), 150, 100, 0, 300, 200));
        var lockedText = model.InteractionState.TooltipText;
        Assert.True(model.InteractionState.TooltipLocked);

        // Move and Leave must NOT overwrite or clear locked tooltip
        model.InteractionState.DataX = 2.0;
        cross.OnEvent(model, new InteractionEvent(PointerEventType.Move, PointerButton.None, new PointerModifiers(), 250, 100, 0, 300, 200));
        Assert.Equal(lockedText, model.InteractionState.TooltipText);

        cross.OnEvent(model, new InteractionEvent(PointerEventType.Leave, PointerButton.None, new PointerModifiers(), 250, 100, 0, 300, 200));
        Assert.Equal(lockedText, model.InteractionState.TooltipText);
        Assert.True(model.InteractionState.ShowCrosshair);
    }

    [Fact]
    public void CategoryTickerRespectsApproxStepAndHistogramHandlesInfiniteSpan()
    {
        var categories = Enumerable.Range(0, 200).Select(i => $"Cat {i}").ToList();
        var ticker = new CategoryTicker(categories);
        var ticks = ticker.GetTicks(new FRange(0, 199), approxStep: 40.0);
        Assert.InRange(ticks.Count, 3, 10);

        var hist = HistogramBuilder.Build(new[] { -1e308, 0.0, 1e308 }, binCount: 4);
        Assert.Equal(4, hist.Data.Count);
        Assert.All(hist.Data, bar => Assert.True(ValidationHelper.IsFinite(bar.X)));
        Assert.Equal(3.0, hist.Data.Sum(b => b.Y));
    }

    [Fact]
    public void ObservableScatterSeriesPerformsIncrementalAppends()
    {
        var source = new ObservableCollection<Point2D>();
        using var series = new ObservableScatterSeries(source, nameof(Point2D.X), nameof(Point2D.Y));
        DataBindingUpdateType? lastType = null;
        series.DataBindingUpdated += (_, args) => lastType = args.UpdateType;

        source.Add(new Point2D { X = 1, Y = 2 });
        source.Add(new Point2D { X = 3, Y = 4 });

        Assert.Equal(2, series.Data.Count);
        Assert.Equal(DataBindingUpdateType.Incremental, lastType);
    }

    [Fact]
    public void ObservableSeriesBindDirectlyToValueTypeCollectionsWithoutBoxingWrapper()
    {
        var points = new ObservableCollection<PointD>
        {
            new(1, 10),
            new(2, 20)
        };

        using var line = new ObservableLineSeries(points, nameof(PointD.X), nameof(PointD.Y));
        using var bar = new ObservableBarSeries(points, nameof(PointD.X), nameof(PointD.Y));
        using var scatter = new ObservableScatterSeries(points, nameof(PointD.X), nameof(PointD.Y));

        Assert.Equal(2, line.Data.Count);
        Assert.Equal(2, bar.Data.Count);
        Assert.Equal(2, scatter.Data.Count);

        points.Add(new PointD(3, 30));
        Assert.Equal(3, line.Data.Count);
        Assert.Equal(3, bar.Data.Count);
        Assert.Equal(3, scatter.Data.Count);
    }

    [Fact]
    public void ConcreteSeriesImplementUnifiedSeriesInterfaces()
    {
        var line = new LineSeries(new[] { new PointD(0, 1), new PointD(1, 2) }) { Title = "Line" };
        var bar = new BarSeries(new[] { new BarPoint(0, 5) }) { Title = "Bar" };
        var scatter = new ScatterSeries(new[] { new PointD(2, 3) }) { Title = "Scatter" };

        ILineSeries asLine = line;
        IBarSeries asBar = bar;
        IScatterSeries asScatter = scatter;

        Assert.Equal(2, asLine.Data.Count);
        Assert.Single(asBar.Data);
        Assert.Single(asScatter.Data);
    }

    [Fact]
    public void CrossPlatformLogAxisAndExportExtensionsWorkWithoutWpf()
    {
        using var model = new ChartModel();
        model.UseLogarithmicXAxis(10.0, 1.0, 1000.0);
        model.UseLogarithmicYAxis(10.0, 1.0, 1000.0);
        model.AddSeries(new LineSeries(new[] { new PointD(1, 1), new PointD(100, 100) }));

        Assert.IsType<LogarithmicAxis>(model.XAxis);
        Assert.IsType<LogarithmicAxis>(model.YAxis);

        using var pngStream = new MemoryStream();
        model.ExportToPng(pngStream, 320, 240);
        Assert.True(pngStream.Length > 100);

        using var svgStream = new MemoryStream();
        model.ExportToSvg(svgStream, 320, 240);
        Assert.True(svgStream.Length > 100);
    }

    [Fact]
    public void ZoomAtMatchesViewportZoomConventionAndRendererSynchronizesAxisScales()
    {
        using var modelA = new ChartModel();
        using var modelB = new ChartModel();
        modelA.XAxis.VisibleRange = new FRange(0, 100);
        modelA.YAxis.VisibleRange = new FRange(0, 100);
        modelB.XAxis.VisibleRange = new FRange(0, 100);
        modelB.YAxis.VisibleRange = new FRange(0, 100);

        modelA.ZoomAt(2.0, 2.0, 50, 50);
        modelB.Viewport.Zoom(2.0, 2.0, new PointD(50, 50));

        Assert.InRange(modelA.XAxis.VisibleRange.Min, modelB.XAxis.VisibleRange.Min - 1e-9, modelB.XAxis.VisibleRange.Min + 1e-9);
        Assert.InRange(modelA.XAxis.VisibleRange.Max, modelB.XAxis.VisibleRange.Max - 1e-9, modelB.XAxis.VisibleRange.Max + 1e-9);

        using var renderer = new SkiaChartRenderer();
        using var bmp = new SKBitmap(500, 350);
        using var canvas = new SKCanvas(bmp);
        renderer.Render(modelA, canvas, 500, 350);

        var plot = PlotLayout.Compute(modelA, 500, 350);
        Assert.InRange(modelA.XAxis.Scale.ToPixels(modelA.XAxis.VisibleRange.Min), plot.Left - 0.5, plot.Left + 0.5);
        Assert.InRange(modelA.XAxis.Scale.ToPixels(modelA.XAxis.VisibleRange.Max), plot.Right - 0.5, plot.Right + 0.5);
        Assert.InRange(modelA.YAxis.Scale.ToPixels(modelA.YAxis.VisibleRange.Min), plot.Bottom - 0.5, plot.Bottom + 0.5);
        Assert.InRange(modelA.YAxis.Scale.ToPixels(modelA.YAxis.VisibleRange.Max), plot.Top - 0.5, plot.Top + 0.5);
    }
}
