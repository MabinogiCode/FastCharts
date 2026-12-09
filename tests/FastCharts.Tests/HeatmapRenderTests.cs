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
    }
}
