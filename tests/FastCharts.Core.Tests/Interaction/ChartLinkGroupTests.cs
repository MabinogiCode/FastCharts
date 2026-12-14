using FastCharts.Core;
using FastCharts.Core.Interactivity;
using FastCharts.Core.Primitives;
using Xunit;

namespace FastCharts.Core.Tests.Interaction
{
    /// <summary>
    /// Tests for cross-chart X axis linking (v1.3, P2-AX-LINK)
    /// </summary>
    public class ChartLinkGroupTests
    {
        [Fact]
        public void LinkedChartsShareXRangeWhenOneZooms()
        {
            using var price = new ChartModel();
            using var indicator = new ChartModel();
            using var link = new ChartLinkGroup();
            link.Add(price);
            link.Add(indicator);

            price.XAxis.VisibleRange = new FRange(10, 20);

            Assert.Equal(10, indicator.XAxis.VisibleRange.Min);
            Assert.Equal(20, indicator.XAxis.VisibleRange.Max);
        }

        [Fact]
        public void LinkedChartsSyncBothDirections()
        {
            using var a = new ChartModel();
            using var b = new ChartModel();
            using var link = new ChartLinkGroup();
            link.Add(a);
            link.Add(b);

            b.XAxis.VisibleRange = new FRange(-5, 5);

            Assert.Equal(-5, a.XAxis.VisibleRange.Min);
            Assert.Equal(5, a.XAxis.VisibleRange.Max);
        }

        [Fact]
        public void NewMemberAdoptsGroupRange()
        {
            using var a = new ChartModel();
            using var b = new ChartModel();
            using var link = new ChartLinkGroup();
            link.Add(a);
            a.XAxis.VisibleRange = new FRange(100, 200);

            link.Add(b);

            Assert.Equal(100, b.XAxis.VisibleRange.Min);
            Assert.Equal(200, b.XAxis.VisibleRange.Max);
        }

        [Fact]
        public void RemovedChartStopsSyncing()
        {
            using var a = new ChartModel();
            using var b = new ChartModel();
            using var link = new ChartLinkGroup();
            link.Add(a);
            link.Add(b);

            Assert.True(link.Remove(b));
            a.XAxis.VisibleRange = new FRange(1, 2);

            Assert.NotEqual(2, b.XAxis.VisibleRange.Max);
        }

        [Fact]
        public void PanOperationPropagatesThroughLink()
        {
            using var a = new ChartModel();
            using var b = new ChartModel();
            using var link = new ChartLinkGroup();
            link.Add(a);
            link.Add(b);
            a.XAxis.VisibleRange = new FRange(0, 10);

            a.Pan(5, 0); // shift X by +5

            Assert.Equal(5, b.XAxis.VisibleRange.Min);
            Assert.Equal(15, b.XAxis.VisibleRange.Max);
        }

        [Fact]
        public void LogAxisSwitchKeepsLinkAlive()
        {
            using var a = new ChartModel();
            using var b = new ChartModel();
            using var link = new ChartLinkGroup();
            link.Add(a);
            link.Add(b);

            a.XAxis.VisibleRange = new FRange(1, 100);
            a.SetXAxisLogarithmic(); // replaces the X axis instance

            a.XAxis.VisibleRange = new FRange(1, 50);
            Assert.Equal(50, b.XAxis.VisibleRange.Max);
        }

        [Fact]
        public void DisposeUnlinksEverything()
        {
            using var a = new ChartModel();
            using var b = new ChartModel();
            var link = new ChartLinkGroup();
            link.Add(a);
            link.Add(b);

            link.Dispose();
            a.XAxis.VisibleRange = new FRange(7, 8);

            Assert.NotEqual(8, b.XAxis.VisibleRange.Max);
        }
    }
}
