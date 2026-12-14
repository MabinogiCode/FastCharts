using FastCharts.Core.Axes;
using FastCharts.Core.Primitives;
using Xunit;

namespace FastCharts.Core.Tests.Axes
{
    public class AxisCoordinatesExtremeRangeTests
    {
        [Fact]
        public void ToNormalizedShouldDistinguishEndsOfAVeryNarrowRange()
        {
            var axis = new NumericAxis();
            var range = new FRange(0, 1e-16);

            Assert.Equal(0, AxisCoordinates.ToNormalized(axis, range, 0));
            Assert.InRange(AxisCoordinates.ToNormalized(axis, range, 1e-16), (1) - (1e-9), (1) + (1e-9));
        }

        [Fact]
        public void ToNormalizedShouldNotOverflowWhenRangeSpanExceedsDoubleMax()
        {
            var axis = new NumericAxis();
            var range = new FRange(-1e308, 1e308);

            Assert.InRange(AxisCoordinates.ToNormalized(axis, range, 0), (0.5) - (1e-12), (0.5) + (1e-12));
            Assert.InRange(AxisCoordinates.FromNormalized(axis, range, 0.5), (0) - (1e295), (0) + (1e295));
        }

        [Fact]
        public void LogAxisShouldKeepSmallPositiveValuesDistinct()
        {
            var axis = new LogarithmicAxis();
            var range = new FRange(1e-13, 1e-10);

            var low = AxisCoordinates.ToNormalized(axis, range, 1e-12);
            var high = AxisCoordinates.ToNormalized(axis, range, 1e-11);

            Assert.InRange(low, (1.0 / 3.0) - (1e-9), (1.0 / 3.0) + (1e-9));
            Assert.InRange(high, (2.0 / 3.0) - (1e-9), (2.0 / 3.0) + (1e-9));
        }

        [Fact]
        public void LogAxisSetVisibleRangeShouldNotOverflowOnHugeValues()
        {
            var axis = new LogarithmicAxis();

            axis.SetVisibleRange(1e200, 1.05e200);

            Assert.True(axis.VisibleRange.Min > 0);
            Assert.False(double.IsNaN(axis.VisibleRange.Max));
            Assert.True(axis.VisibleRange.Max > axis.VisibleRange.Min);
        }

        [Fact]
        public void VisibleRangeShouldAcceptUpdatesBelowAbsoluteEpsilon()
        {
            var axis = new NumericAxis();

            axis.VisibleRange = new FRange(0, 1e-20);
            axis.VisibleRange = new FRange(0, 2e-20);

            Assert.Equal(2e-20, axis.VisibleRange.Max);
        }
    }
}
