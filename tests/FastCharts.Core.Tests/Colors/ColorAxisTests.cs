using FastCharts.Core.Colors;
using FastCharts.Core.Primitives;
using FluentAssertions;
using Xunit;

namespace FastCharts.Core.Tests.Colors
{
    public class ColorAxisTests
    {
        [Fact]
        public void AutoRangeShouldFollowFitTo()
        {
            var axis = new ColorAxis();

            axis.FitTo(10, 20);

            axis.Range.Min.Should().Be(10);
            axis.Range.Max.Should().Be(20);
        }

        [Fact]
        public void SettingRangeShouldDisableAutoRangeAndIgnoreFitTo()
        {
            var axis = new ColorAxis { Range = new FRange(0, 5) };

            axis.FitTo(10, 20);

            axis.AutoRange.Should().BeFalse();
            axis.Range.Max.Should().Be(5);
        }

        [Fact]
        public void FitToShouldIgnoreNonFiniteBounds()
        {
            var axis = new ColorAxis();

            axis.FitTo(double.NaN, double.PositiveInfinity);

            axis.Range.Min.Should().Be(0);
            axis.Range.Max.Should().Be(1);
        }

        [Fact]
        public void FitToShouldWidenAFlatRange()
        {
            var axis = new ColorAxis();

            axis.FitTo(3, 3);

            axis.Range.Size.Should().BeGreaterThan(0);
            axis.Normalize(3).Should().BeApproximately(0.5, 1e-9);
        }

        [Fact]
        public void NormalizeShouldClampAndKeepNaN()
        {
            var axis = new ColorAxis { Range = new FRange(0, 10) };

            axis.Normalize(-5).Should().Be(0);
            axis.Normalize(5).Should().BeApproximately(0.5, 1e-9);
            axis.Normalize(50).Should().Be(1);
            double.IsNaN(axis.Normalize(double.NaN)).Should().BeTrue();
        }

        [Fact]
        public void GetColorShouldReturnNoDataColorForNaN()
        {
            var axis = new ColorAxis { NoDataColor = new ColorRgba(1, 2, 3, 4) };

            var color = axis.GetColor(double.NaN);

            color.R.Should().Be(1);
            color.A.Should().Be(4);
        }
    }
}
