using System;
using System.Linq;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using Xunit;

namespace FastCharts.Core.Tests.Series
{
    /// <summary>
    /// Performance-contract tests for LineSeries.GetRenderData:
    /// hot paths must not copy data, and the resample cache must stay coherent.
    /// </summary>
    public class LineSeriesRenderDataTests
    {
        [Fact]
        public void GetRenderDataSmallDatasetReturnsBackingListWithoutCopy()
        {
            var series = new LineSeries(new[] { new PointD(0, 0), new PointD(1, 1) });

            var first = series.GetRenderData(800);
            var second = series.GetRenderData(800);

            Assert.True(ReferenceEquals(first, second), "small datasets must not be copied on every frame");
            Assert.True(ReferenceEquals(first, series.Data));
        }

        [Fact]
        public void GetRenderDataResamplingDisabledReturnsBackingList()
        {
            var series = new LineSeries(Enumerable.Range(0, 5000).Select(i => new PointD(i, i)))
            {
                EnableAutoResampling = false
            };

            var renderData = series.GetRenderData(800);

            Assert.True(ReferenceEquals(renderData, series.Data));
        }

        [Fact]
        public void GetRenderDataAboveThresholdUsesCachedResample()
        {
            var series = new LineSeries(Enumerable.Range(0, 10000).Select(i => new PointD(i, Math.Sin(i * 0.01))));

            var first = series.GetRenderData(500);
            var second = series.GetRenderData(500);

            Assert.True(first.Count < 10000);
            Assert.True(ReferenceEquals(first, second), "same viewport and unchanged data must hit the cache");
        }

        [Fact]
        public void GetRenderDataCacheInvalidatedWhenPointAdded()
        {
            var series = new LineSeries(Enumerable.Range(0, 10000).Select(i => new PointD(i, i)));

            var first = series.GetRenderData(500);
            series.AddPoint(new PointD(10000, 10000));
            var second = series.GetRenderData(500);

            Assert.False(ReferenceEquals(first, second), "adding a point must invalidate the resample cache");
            Assert.Equal(10000, second[second.Count - 1].X);
        }

        [Fact]
        public void GetRenderDataCacheInvalidatedWhenViewportChanges()
        {
            var series = new LineSeries(Enumerable.Range(0, 10000).Select(i => new PointD(i, i)));

            var narrow = series.GetRenderData(200);
            var wide = series.GetRenderData(2000);

            Assert.True(wide.Count > narrow.Count);
        }

        [Fact]
        public void ReplacePointsSwapsContentAndInvalidatesCache()
        {
            var series = new LineSeries(new[] { new PointD(0, 0) });

            series.ReplacePoints(new[] { new PointD(5, 5), new PointD(6, 6) });

            Assert.Equal(2, series.Data.Count);
            Assert.Equal(5, series.Data[0].X);
        }
    }
}
