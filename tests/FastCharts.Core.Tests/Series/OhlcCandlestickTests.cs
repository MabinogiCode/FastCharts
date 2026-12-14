using System.Linq;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using Xunit;

namespace FastCharts.Core.Tests.Series
{
    /// <summary>
    /// Tests for enhanced candlestick features (v1.3): bull/bear colors, volume
    /// </summary>
    public class OhlcCandlestickTests
    {
        [Fact]
        public void OhlcPointVolumeIsOptional()
        {
            var withoutVolume = new OhlcPoint(1, 10, 12, 9, 11);
            var withVolume = new OhlcPoint(1, 10, 12, 9, 11, 5000);

            Assert.Null(withoutVolume.Volume);
            Assert.Equal(5000, withVolume.Volume);
        }

        [Fact]
        public void OhlcSeriesColorAndVolumeDefaults()
        {
            var series = new OhlcSeries();

            Assert.Null(series.BullColor);
            Assert.Null(series.BearColor);
            Assert.False(series.ShowVolume);
            Assert.Equal(0.2, series.VolumePaneRatio);
            Assert.Equal(0.35, series.VolumeOpacity);
        }

        [Fact]
        public void OhlcSeriesCustomColorsAreStored()
        {
            var series = new OhlcSeries
            {
                BullColor = new ColorRgba(0, 200, 80),
                BearColor = new ColorRgba(220, 40, 40)
            };

            Assert.Equal(200, series.BullColor!.Value.G);
            Assert.Equal(220, series.BearColor!.Value.R);
        }

        [Fact]
        public void OhlcSeriesWithVolumeRangesUnaffected()
        {
            // Volume renders in an overlay band; it must not distort the price Y range
            var series = new OhlcSeries(new[]
            {
                new OhlcPoint(0, 10, 15, 8, 12, 1_000_000),
                new OhlcPoint(1, 12, 18, 11, 17, 2_000_000)
            });

            var yRange = series.GetYRange();

            Assert.Equal(8, yRange.Min);
            Assert.Equal(18, yRange.Max);
        }

        [Fact]
        public void OhlcSeriesRendersWithVolumeAndCustomColors()
        {
            using var model = new FastCharts.Core.ChartModel();
            var series = new OhlcSeries(Enumerable.Range(0, 30).Select(i =>
                new OhlcPoint(i, 100 + i, 105 + i, 95 + i, (i % 2 == 0) ? 103 + i : 97 + i, 1000 + (i * 10))))
            {
                ShowVolume = true,
                BullColor = new ColorRgba(0, 200, 80),
                BearColor = new ColorRgba(220, 40, 40)
            };
            model.AddSeries(series);

            var renderer = new FastCharts.Rendering.Skia.SkiaChartRenderer();
            using var stream = new System.IO.MemoryStream();

            // Full render pipeline must succeed with volume band enabled
            renderer.ExportPng(model, stream, 800, 600);

            Assert.True(stream.Length > 0);
        }
    }
}
