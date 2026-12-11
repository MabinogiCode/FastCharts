using System;
using FastCharts.Core;
using FastCharts.Core.Axes;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using FastCharts.Rendering.Skia;
using FluentAssertions;
using SkiaSharp;
using Xunit;

namespace FastCharts.Core.Tests
{
    public class SkiaChartRendererContractTests
    {
        [Fact]
        public void RenderToBitmapWithTransparentBackgroundShouldLeaveMarginAndPlotUnpainted()
        {
            using var model = new ChartModel();
            model.AddSeries(new LineSeries(new[] { new PointD(0, 0), new PointD(100, 100) }));
            var renderer = new SkiaChartRenderer();

            using var transparent = renderer.RenderToBitmap(model, 400, 300, transparentBackground: true);
            using var opaque = renderer.RenderToBitmap(model, 400, 300, transparentBackground: false);

            transparent.GetPixel(1, 1).Alpha.Should().Be(0);
            opaque.GetPixel(1, 1).Alpha.Should().Be(255);
            CountTransparent(transparent, 150, 30, 250, 80).Should().BeGreaterThan(5000 / 2);
            CountTransparent(opaque, 150, 30, 250, 80).Should().Be(0);
        }

        [Fact]
        public void RenderShouldThrowWhenCalledWhileAnotherRenderIsRunningOnTheSameRenderer()
        {
            using var model = new ChartModel();
            model.AddSeries(new LineSeries(new[] { new PointD(0, 0), new PointD(100, 100) }));
            var renderer = new SkiaChartRenderer();
            Exception? reentrant = null;
            ((NumericAxis)model.XAxis).NumberFormatter = new ReentrantNumberFormatter(() =>
            {
                try
                {
                    using var inner = new SKBitmap(100, 100);
                    using var innerCanvas = new SKCanvas(inner);
                    renderer.Render(model, innerCanvas, 100, 100);
                }
                catch (InvalidOperationException ex)
                {
                    reentrant = ex;
                }
            });

            using var bitmap = new SKBitmap(400, 300);
            using var canvas = new SKCanvas(bitmap);
            renderer.Render(model, canvas, 400, 300);

            reentrant.Should().NotBeNull();
            renderer.Invoking(r => r.Render(model, canvas, 400, 300)).Should().NotThrow<InvalidOperationException>("the guard is released after each render");
        }

        private static int CountTransparent(SKBitmap bitmap, int left, int top, int right, int bottom)
        {
            var count = 0;
            for (var y = top; y < bottom; y++)
            {
                for (var x = left; x < right; x++)
                {
                    if (bitmap.GetPixel(x, y).Alpha == 0)
                    {
                        count++;
                    }
                }
            }

            return count;
        }
    }
}
