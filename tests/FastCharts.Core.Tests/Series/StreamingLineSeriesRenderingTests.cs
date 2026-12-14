using System;
using System.Linq;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using Xunit;

namespace FastCharts.Core.Tests.Series
{
    /// <summary>
    /// Regression tests: streaming series data must be visible through the base
    /// LineSeries contract used by renderers and range calculation services.
    /// </summary>
    public class StreamingLineSeriesRenderingTests
    {
        [Fact]
        public void GetRenderDataThroughBaseReferenceReturnsStreamedPoints()
        {
            // Renderers hold LineSeries references; streamed points must flow through
            LineSeries series = new StreamingLineSeries(maxPointCount: 100);
            ((StreamingLineSeries)series).AppendPoint(new PointD(1, 10));
            ((StreamingLineSeries)series).AppendPoint(new PointD(2, 20));

            var renderData = series.GetRenderData(800);

            Assert.Equal(2, renderData.Count);
            Assert.Equal(1, renderData[0].X);
            Assert.Equal(20, renderData[1].Y);
        }

        [Fact]
        public void DataThroughBaseReferenceSeesStreamedPoints()
        {
            LineSeries series = new StreamingLineSeries();
            ((StreamingLineSeries)series).AppendPoints(new[] { new PointD(1, 1), new PointD(2, 2), new PointD(3, 3) });

            Assert.Equal(3, series.Data.Count);
            Assert.False(series.IsEmpty);
        }

        [Fact]
        public void RangeProviderThroughInterfaceUsesStreamedPoints()
        {
            var streaming = new StreamingLineSeries();
            streaming.AppendPoints(new[] { new PointD(5, -3), new PointD(15, 7) });

            var provider = (ISeriesRangeProvider)streaming;
            Assert.True(provider.TryGetRanges(out var xRange, out var yRange));

            Assert.Equal(5, xRange.Min);
            Assert.Equal(15, xRange.Max);
            Assert.Equal(-3, yRange.Min);
            Assert.Equal(7, yRange.Max);
        }

        [Fact]
        public void MaxPointCountTrimsOldestPoints()
        {
            var streaming = new StreamingLineSeries(maxPointCount: 5);
            streaming.AppendPoints(Enumerable.Range(0, 10).Select(i => new PointD(i, i)));

            Assert.Equal(5, streaming.PointCount);
            Assert.Equal(5, streaming.Data[0].X); // Oldest points trimmed FIFO
        }

        [Fact]
        public void PointsRemovedEventFiresOnTrim()
        {
            var streaming = new StreamingLineSeries(maxPointCount: 3);
            var removed = 0;
            streaming.PointsRemoved += (_, args) => removed += args.PointsRemoved;

            streaming.AppendPoints(Enumerable.Range(0, 8).Select(i => new PointD(i, i)));

            Assert.Equal(5, removed);
        }

        [Fact]
        public void NonTimeXValuesDoNotBreakTrimming()
        {
            // X values far outside the OADate range must not throw
            var streaming = new StreamingLineSeries(maxPointCount: 10, rollingWindow: TimeSpan.FromMinutes(5));

            var act = () => streaming.AppendPoint(new PointD(1e12, 42));

            Assert.Null(Record.Exception(act));
            Assert.Equal(1, streaming.PointCount);
        }

        [Fact]
        public void GetRenderDataLargeStreamIsResampled()
        {
            var streaming = new StreamingLineSeries();
            streaming.AutoResampleThreshold = 500;
            streaming.AppendPoints(Enumerable.Range(0, 5000).Select(i => new PointD(i, Math.Sin(i * 0.01))));

            LineSeries asBase = streaming;
            var renderData = asBase.GetRenderData(400);

            Assert.True(renderData.Count < 5000);
            Assert.True(renderData.Count > 2);
            Assert.Equal(0, renderData[0].X); // LTTB keeps endpoints
            Assert.Equal(4999, renderData[renderData.Count - 1].X);
        }
    }
}
