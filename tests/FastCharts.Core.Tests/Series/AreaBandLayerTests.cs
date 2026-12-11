using FastCharts.Core;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using FastCharts.Rendering.Skia;
using FluentAssertions;
using SkiaSharp;
using Xunit;

namespace FastCharts.Core.Tests.Series
{
    public class AreaBandLayerTests
    {
        [Fact]
        public void AreaSeriesShouldFillTheLowerLeftCornerOfAFlatArea()
        {
            using var model = new ChartModel();
            model.AddSeries(new AreaSeries(new[] { new PointD(0, 10), new PointD(100, 10) }) { Baseline = 0 });
            using var bitmap = new SKBitmap(400, 300);
            using var canvas = new SKCanvas(bitmap);

            new SkiaChartRenderer().Render(model, canvas, 400, 300);

            // Lower-left of the plot, below the diagonal produced by the former unclosed path.
            bitmap.GetPixel(100, 250).Should().NotBe(bitmap.GetPixel(2, 2));
        }
    }
}
