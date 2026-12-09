using FastCharts.Core;
using FastCharts.Core.Colors;
using FastCharts.Core.Primitives;
using FastCharts.Tests.Helpers;
using SkiaSharp;
using Xunit;

namespace FastCharts.Tests
{
    public class HeatmapRenderTests
    {
        private static ChartModel TwoCellModel()
        {
            var model = new ChartModel();
            model.ColorAxis.Gradient = ColorGradients.Grayscale;
            model.Legend.IsVisible = false;
            model.AddHeatmap(new[] { 0.0, 10.0 }, 2, 1, 0, 2, 0, 1);
            ChartRenderTestHelper.SetVisibleRange(model, 0, 2, 0, 1);
            return model;
        }

        [Fact]
        public void HeatmapShouldColorCellsThroughTheGradient()
        {
            var (bmp, _) = ChartRenderTestHelper.Render(TwoCellModel(), 600, 300);
            var area = FastCharts.Core.Helpers.PlotLayout.Compute(TwoCellModel(), 600, 300);
            var y = (int)(area.Top + (area.Height / 2));

            var dark = bmp.GetPixel((int)(area.Left + (area.Width * 0.25)), y);
            var light = bmp.GetPixel((int)(area.Left + (area.Width * 0.75)), y);

            Assert.True(dark.Red < 40, $"Expected the low cell to be dark, got {dark}");
            Assert.True(light.Red > 215, $"Expected the high cell to be light, got {light}");
        }

        [Fact]
        public void HeatmapShouldDrawAColorBarRightOfThePlot()
        {
            var model = TwoCellModel();
            var (bmp, _) = ChartRenderTestHelper.Render(model, 600, 300);
            var area = FastCharts.Core.Helpers.PlotLayout.Compute(model, 600, 300);
            var barX = (int)(area.Left + area.Width + 14 + 7);

            var top = bmp.GetPixel(barX, (int)area.Top + 3);
            var bottom = bmp.GetPixel(barX, (int)(area.Top + area.Height) - 3);

            Assert.True(top.Red > 215, $"Expected the top of the bar to be light, got {top}");
            Assert.True(bottom.Red < 40, $"Expected the bottom of the bar to be dark, got {bottom}");
        }

        [Fact]
        public void HiddenColorAxisShouldNotDrawTheBar()
        {
            var model = TwoCellModel();
            model.ColorAxis.IsVisible = false;
            var (bmp, _) = ChartRenderTestHelper.Render(model, 600, 300);
            var area = FastCharts.Core.Helpers.PlotLayout.Compute(model, 600, 300);
            var barX = (int)(area.Left + area.Width + 14 + 7);

            var px = bmp.GetPixel(barX, (int)area.Top + 3);

            Assert.Equal(bmp.GetPixel(598, 2), px);
        }

        [Fact]
        public void NaNCellsShouldStayTransparent()
        {
            var model = new ChartModel();
            model.AddHeatmap(new[] { double.NaN, 1.0 }, 2, 1, 0, 2, 0, 1);
            ChartRenderTestHelper.SetVisibleRange(model, 0, 2, 0, 1);
            var (bmp, _) = ChartRenderTestHelper.Render(model, 600, 300);
            var area = FastCharts.Core.Helpers.PlotLayout.Compute(model, 600, 300);
            var y = (int)(area.Top + (area.Height / 2));

            var empty = bmp.GetPixel((int)(area.Left + (area.Width * 0.25)), y);
            var filled = bmp.GetPixel((int)(area.Left + (area.Width * 0.75)), y);

            Assert.NotEqual(empty, filled);
        }

        [Fact]
        public void LogarithmicYAxisShouldPlaceCellsThroughTheAxis()
        {
            // Two rows over Y 1..100: the row boundary is at 50.5, i.e. high on a log axis
            var model = new ChartModel();
            model.ColorAxis.Gradient = ColorGradients.Grayscale;
            model.Legend.IsVisible = false;
            model.AddHeatmap(new[] { 0.0, 10.0 }, 1, 2, 0, 1, 1, 100);
            model.SetYAxisLogarithmic();
            model.YAxis.VisibleRange = new FRange(1, 100);
            ChartRenderTestHelper.SetVisibleRange(model, 0, 1, 1, 100);

            var (bmp, _) = ChartRenderTestHelper.Render(model, 600, 300);
            var area = FastCharts.Core.Helpers.PlotLayout.Compute(model, 600, 300);
            var x = (int)(area.Left + (area.Width / 2));

            // 70% of the height is value 25 on the log axis: still the low (dark) row
            var low = bmp.GetPixel(x, (int)(area.Top + (area.Height * 0.3)));
            // 95% of the height is value ~80: the high (light) row
            var high = bmp.GetPixel(x, (int)(area.Top + (area.Height * 0.05)));

            Assert.True(low.Red < 40, $"Expected the lower row to reach 70% of the height, got {low}");
            Assert.True(high.Red > 215, $"Expected the upper row at the top, got {high}");
        }

        [Fact]
        public void SecondaryAxisHeatmapShouldUseTheSecondaryScale()
        {
            var model = new ChartModel();
            model.ColorAxis.Gradient = ColorGradients.Grayscale;
            model.Legend.IsVisible = false;
            model.EnsureSecondaryYAxis();
            var heatmap = model.AddHeatmap(new[] { 0.0, 10.0 }, 1, 2, 0, 1, 0, 100);
            heatmap.YAxisIndex = 1;
            ChartRenderTestHelper.SetVisibleRange(model, 0, 1, 0, 1);
            model.YAxisSecondary!.VisibleRange = new FRange(0, 100);

            var (bmp, _) = ChartRenderTestHelper.Render(model, 600, 300);
            var area = FastCharts.Core.Helpers.PlotLayout.Compute(model, 600, 300);
            var x = (int)(area.Left + (area.Width / 2));

            var top = bmp.GetPixel(x, (int)(area.Top + (area.Height * 0.25)));
            var bottom = bmp.GetPixel(x, (int)(area.Top + (area.Height * 0.75)));

            Assert.True(top.Red > 215, $"Expected the upper half to use the secondary scale, got {top}");
            Assert.True(bottom.Red < 40, $"Expected the lower half to be the low row, got {bottom}");
        }

        [Fact]
        public void ChangingValuesShouldRefreshTheCachedImage()
        {
            var model = TwoCellModel();
            var heatmap = (FastCharts.Core.Series.HeatmapSeries)model.Series[0];
            var renderer = new FastCharts.Rendering.Skia.SkiaChartRenderer();
            using var bmp = new SKBitmap(600, 300);
            using var canvas = new SKCanvas(bmp);
            renderer.Render(model, canvas, 600, 300);
            var area = FastCharts.Core.Helpers.PlotLayout.Compute(model, 600, 300);
            var px = (int)(area.Left + (area.Width * 0.25));
            var py = (int)(area.Top + (area.Height / 2));
            var before = bmp.GetPixel(px, py);

            heatmap.SetValues(new[] { 10.0, 0.0 });
            renderer.Render(model, canvas, 600, 300);
            var after = bmp.GetPixel(px, py);

            Assert.True(before.Red < 40, $"Expected dark before, got {before}");
            Assert.True(after.Red > 215, $"Expected light after SetValues, got {after}");
        }
    }
}
