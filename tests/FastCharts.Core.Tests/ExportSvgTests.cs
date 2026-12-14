using System;
using System.Collections.Generic;
using System.IO;
using FastCharts.Core;
using FastCharts.Core.Series;
using FastCharts.Core.Services;
using FastCharts.Rendering.Skia;
using Xunit;

namespace FastCharts.Core.Tests
{
    /// <summary>
    /// Tests for SVG vector export (v1.2)
    /// </summary>
    public class ExportSvgTests
    {
        private static ChartModel CreateModel()
        {
            var model = new ChartModel();
            model.AddSeries(new Dictionary<double, double> { [0] = 1, [1] = 3, [2] = 2 }, "svg-series");
            return model;
        }

        [Fact]
        public void ExportSvgWritesSvgDocument()
        {
            using var model = CreateModel();
            var renderer = new SkiaChartRenderer();
            using var stream = new MemoryStream();

            renderer.ExportSvg(model, stream, 640, 480);

            Assert.True(stream.Length > 0);
            var svg = System.Text.Encoding.UTF8.GetString(stream.ToArray());
            Assert.Contains("<svg", svg);
            Assert.Contains("640", svg);
        }

        [Fact]
        public void ExportSvgContainsVectorPathsNotJustAnImage()
        {
            using var model = CreateModel();
            var renderer = new SkiaChartRenderer();
            using var stream = new MemoryStream();

            renderer.ExportSvg(model, stream, 400, 300);

            var svg = System.Text.Encoding.UTF8.GetString(stream.ToArray());
            Assert.Contains("path", svg);
        }

        [Fact]
        public void ExportSvgInvalidArgumentsThrow()
        {
            using var model = CreateModel();
            var renderer = new SkiaChartRenderer();
            using var stream = new MemoryStream();

            Assert.Throws<ArgumentNullException>(() => renderer.ExportSvg(null!, stream, 100, 100));
            Assert.Throws<ArgumentNullException>(() => renderer.ExportSvg(model, null!, 100, 100));
            Assert.Throws<ArgumentOutOfRangeException>(() => renderer.ExportSvg(model, stream, 0, 100));
        }

        [Fact]
        public void ChartExportServiceExportsSvgStringAndFile()
        {
            using var model = CreateModel();
            var service = new ChartExportService(new SkiaChartRenderer());

            var svg = service.ExportToSvgString(model, 320, 240);
            Assert.Contains("<svg", svg);

            var path = Path.Combine(Path.GetTempPath(), $"fastcharts-test-{Guid.NewGuid():N}.svg");
            try
            {
                service.ExportToSvgFile(model, path, 320, 240);
                Assert.True(File.Exists(path));
                Assert.True(new FileInfo(path).Length > 0);
            }
            finally
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }

        [Fact]
        public void ExportSvgWithSplineAndMarkersSucceeds()
        {
            using var model = new ChartModel();
            var series = model.AddSeries(new Dictionary<double, double> { [0] = 1, [1] = 4, [2] = 2, [3] = 5 });
            series.Smoothing = LineSmoothing.Spline;
            series.ShowMarkers = true;
            series.MarkerShape = MarkerShape.Diamond;

            var renderer = new SkiaChartRenderer();
            using var stream = new MemoryStream();

            renderer.ExportSvg(model, stream, 500, 300);

            Assert.True(stream.Length > 0);
        }
    }
}
