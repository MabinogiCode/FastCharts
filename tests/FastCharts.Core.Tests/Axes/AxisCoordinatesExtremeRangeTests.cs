using FastCharts.Core.Axes;
using FastCharts.Core.Primitives;
using FluentAssertions;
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

            AxisCoordinates.ToNormalized(axis, range, 0).Should().Be(0);
            AxisCoordinates.ToNormalized(axis, range, 1e-16).Should().BeApproximately(1, 1e-9);
        }

        [Fact]
        public void ToNormalizedShouldNotOverflowWhenRangeSpanExceedsDoubleMax()
        {
            var axis = new NumericAxis();
            var range = new FRange(-1e308, 1e308);

            AxisCoordinates.ToNormalized(axis, range, 0).Should().BeApproximately(0.5, 1e-12);
            AxisCoordinates.FromNormalized(axis, range, 0.5).Should().BeApproximately(0, 1e295);
        }

        [Fact]
        public void LogAxisShouldKeepSmallPositiveValuesDistinct()
        {
            var axis = new LogNumericAxis();
            var range = new FRange(1e-13, 1e-10);

            var low = AxisCoordinates.ToNormalized(axis, range, 1e-12);
            var high = AxisCoordinates.ToNormalized(axis, range, 1e-11);

            low.Should().BeApproximately(1.0 / 3.0, 1e-9);
            high.Should().BeApproximately(2.0 / 3.0, 1e-9);
        }

        [Fact]
        public void LogAxisSetVisibleRangeShouldNotOverflowOnHugeValues()
        {
            var axis = new LogNumericAxis();

            axis.SetVisibleRange(1e200, 1.05e200);

            axis.VisibleRange.Min.Should().BeGreaterThan(0);
            double.IsNaN(axis.VisibleRange.Max).Should().BeFalse();
            axis.VisibleRange.Max.Should().BeGreaterThan(axis.VisibleRange.Min);
        }

        [Fact]
        public void VisibleRangeShouldAcceptUpdatesBelowAbsoluteEpsilon()
        {
            var axis = new NumericAxis();

            axis.VisibleRange = new FRange(0, 1e-20);
            axis.VisibleRange = new FRange(0, 2e-20);

            axis.VisibleRange.Max.Should().Be(2e-20);
        }
    }
}
