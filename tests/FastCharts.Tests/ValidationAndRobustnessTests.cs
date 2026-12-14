using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FastCharts.Core;
using FastCharts.Core.Axes;
using FastCharts.Core.Helpers;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using FastCharts.Rendering.Skia;
using SkiaSharp;
using Xunit;

namespace FastCharts.Tests
{
    /// <summary>
    /// ? NEW: Tests for improved validation and robustness
    /// </summary>
    public class ValidationAndRobustnessTests
    {
        [Fact]
        public void ChartModelZoomAtValidatesParameters()
        {
            // Arrange
            var model = new ChartModel();
            model.XAxis.SetVisibleRange(0, 100);
            model.YAxis.SetVisibleRange(0, 100);

            // Act & Assert - Invalid zoom factors
            var ex1 = Assert.Throws<ArgumentOutOfRangeException>(() => model.ZoomAt(double.NaN, 1.0, 50, 50));
            Assert.Equal("factorX", ex1.ParamName);

            var ex2 = Assert.Throws<ArgumentOutOfRangeException>(() => model.ZoomAt(0, 1.0, 50, 50));
            Assert.Equal("factorX", ex2.ParamName);

            var ex3 = Assert.Throws<ArgumentOutOfRangeException>(() => model.ZoomAt(1.0, double.PositiveInfinity, 50, 50));
            Assert.Equal("factorY", ex3.ParamName);

            // Invalid center coordinates
            var ex4 = Assert.Throws<ArgumentOutOfRangeException>(() => model.ZoomAt(1.0, 1.0, double.NaN, 50));
            Assert.Equal("centerDataX", ex4.ParamName);
        }

        [Fact]
        public void ChartModelPanValidatesParameters()
        {
            // Arrange
            var model = new ChartModel();
            model.XAxis.SetVisibleRange(0, 100);
            model.YAxis.SetVisibleRange(0, 100);

            // Act & Assert
            var ex1 = Assert.Throws<ArgumentOutOfRangeException>(() => model.Pan(double.NaN, 10));
            Assert.Equal("deltaDataX", ex1.ParamName);

            var ex2 = Assert.Throws<ArgumentOutOfRangeException>(() => model.Pan(10, double.PositiveInfinity));
            Assert.Equal("deltaDataY", ex2.ParamName);
        }

        [Fact]
        public void SkiaChartRendererRenderValidatesParameters()
        {
            // Arrange
            var renderer = new SkiaChartRenderer();
            var model = new ChartModel();
            using var bitmap = new SKBitmap(100, 100);
            using var canvas = new SKCanvas(bitmap);

            // Act & Assert
            var ex1 = Assert.Throws<ArgumentNullException>(() => renderer.Render(null!, canvas, 100, 100));
            Assert.Equal("model", ex1.ParamName);

            var ex2 = Assert.Throws<ArgumentNullException>(() => renderer.Render(model, null!, 100, 100));
            Assert.Equal("canvas", ex2.ParamName);

            var ex3 = Assert.Throws<ArgumentOutOfRangeException>(() => renderer.Render(model, canvas, 0, 100));
            Assert.Equal("pixelWidth", ex3.ParamName);

            var ex4 = Assert.Throws<ArgumentOutOfRangeException>(() => renderer.Render(model, canvas, 100, -5));
            Assert.Equal("pixelHeight", ex4.ParamName);
        }

        [Fact]
        public void SkiaChartRendererRenderValidatesRanges()
        {
            // Arrange
            var renderer = new SkiaChartRenderer();
            var model = new ChartModel();

            // Set up a valid model first
            model.XAxis.SetVisibleRange(0, 100);
            model.YAxis.SetVisibleRange(0, 100);

            // Then directly set an invalid range (bypassing SetVisibleRange validation)
            ((AxisBase)model.XAxis).VisibleRange = new FRange(double.NaN, 100);

            using var bitmap = new SKBitmap(100, 100);
            using var canvas = new SKCanvas(bitmap);

            // Act & Assert
            var ex = Assert.Throws<InvalidOperationException>(() => renderer.Render(model, canvas, 100, 100));
            Assert.Contains("X-axis visible range is invalid", ex.Message);
        }

        [Fact]
        public async Task SkiaChartRendererRenderAsyncSupportsCancellation()
        {
            // Arrange
            var renderer = new SkiaChartRenderer();
            var model = new ChartModel();
            var points = Enumerable.Range(0, 1000)
                .Select(i => new PointD(i, Math.Sin(i * 0.1)))
                .ToArray();
            model.AddSeries(new LineSeries(points));

            using var bitmap = new SKBitmap(1000, 1000);
            using var canvas = new SKCanvas(bitmap);
            using var cts = new CancellationTokenSource();

            // Act
            cts.Cancel(); // Cancel immediately

            // Assert
            await Assert.ThrowsAsync<OperationCanceledException>(() => renderer.RenderAsync(model, canvas, 1000, 1000, cts.Token));
        }

        [Fact]
        public async Task SkiaChartRendererExportPngAsyncWorksCorrectly()
        {
            // Arrange
            var renderer = new SkiaChartRenderer();
            var model = new ChartModel();
            var points = new[] { new PointD(0, 0), new PointD(100, 100) };
            model.AddSeries(new LineSeries(points));

            using var stream = new MemoryStream();

            // Act
            await renderer.ExportPngAsync(model, stream, 200, 200);

            // Assert
            Assert.True(stream.Length > 0);
            stream.Position = 0;

            // Verify PNG header
            var header = new byte[8];
            await stream.ReadAsync(header, 0, 8);
            Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, header.Take(4).ToArray()); // PNG signature
        }

        [Fact]
        public void ChartModelDisposeHandlesResourcesCorrectly()
        {
            // Arrange
            var model = new ChartModel();
            var points = new[] { new PointD(0, 0), new PointD(100, 100) };
            model.AddSeries(new LineSeries(points));

            // Act & Assert - Should not throw
            Assert.Null(Record.Exception(() => model.Dispose()));

            // Multiple dispose calls should be safe
            Assert.Null(Record.Exception(() => model.Dispose()));
        }
    }
}