using System.IO;
using System.Linq;
using FastCharts.Core;
using FastCharts.Core.Axes;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using FastCharts.Rendering.Skia;
using FastCharts.Rendering.Skia.Rendering;


using SkiaSharp;

using Xunit;

namespace FastCharts.Core.Tests.Axes;

/// <summary>
/// Regression tests: rendering used to map every axis linearly, so logarithmic axes were drawn
/// as linear ones (10 on a [1, 100] log axis landed at 9% of the height instead of 50%).
/// </summary>
public class LogAxisRenderingTests
{
    [Fact]
    public void PixelMapperMapsLogAxisLogarithmically()
    {
        // Arrange
        var axis = new LogarithmicAxis();
        axis.SetVisibleRange(1, 100);
        var plot = new SKRect(0, 0, 100, 100);

        // Act
        var py = PixelMapper.Y(10.0, axis, plot);

        // Assert
        Assert.InRange(py, (50f) - (1e-3f), (50f) + (1e-3f));
    }

    [Fact]
    public void PixelMapperMapsLinearAxisLinearly()
    {
        // Arrange
        var axis = new NumericAxis { VisibleRange = new FRange(0, 200) };
        var plot = new SKRect(10, 0, 110, 100);

        // Act
        var px = PixelMapper.X(50.0, axis, plot);

        // Assert
        Assert.InRange(px, (35f) - (1e-3f), (35f) + (1e-3f));
    }

    [Fact]
    public void PixelMapperRoundTripsOnLogAxis()
    {
        // Arrange
        var axis = new LogarithmicAxis();
        axis.SetVisibleRange(1, 10000);
        var plot = new SKRect(0, 0, 400, 300);

        // Act
        var px = PixelMapper.X(316.0, axis, plot);
        var value = PixelMapper.ToDataX(px, axis, plot);

        // Assert
        Assert.InRange(value, (316.0) - (0.01), (316.0) + (0.01));
    }

    [Fact]
    public void SwitchingToLogAxisWithSameRangeRebuildsCachedGeometry()
    {
        // Arrange: warm the line geometry cache with a linear Y axis
        using var model = new ChartModel();
        model.AddSeries(new LineSeries(Enumerable.Range(1, 100).Select(i => new PointD(i, i * i))));
        model.YAxis.VisibleRange = new FRange(1, 10000);
        using var warmRenderer = new SkiaChartRenderer();
        ExportBytes(warmRenderer, model);

        // Act: same visible range, different transform
        model.SetYAxisLogarithmic();
        var fromWarmCache = ExportBytes(warmRenderer, model);
        using var freshRenderer = new SkiaChartRenderer();
        var fromScratch = ExportBytes(freshRenderer, model);

        // Assert
        Assert.Equal(new FRange(1, 10000), model.YAxis.VisibleRange);
        Assert.Equal(fromScratch, fromWarmCache);
    }

    private static byte[] ExportBytes(SkiaChartRenderer renderer, ChartModel model)
    {
        using var stream = new MemoryStream();
        renderer.ExportPng(model, stream, 640, 400);
        return stream.ToArray();
    }
}
