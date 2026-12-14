using FastCharts.Core.Colors;
using FastCharts.Core.Primitives;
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

            Assert.Equal(10, axis.Range.Min);
            Assert.Equal(20, axis.Range.Max);
        }

        [Fact]
        public void SettingRangeShouldDisableAutoRangeAndIgnoreFitTo()
        {
            var axis = new ColorAxis { Range = new FRange(0, 5) };

            axis.FitTo(10, 20);

            Assert.False(axis.AutoRange);
            Assert.Equal(5, axis.Range.Max);
        }

        [Fact]
        public void FitToShouldIgnoreNonFiniteBounds()
        {
            var axis = new ColorAxis();

            axis.FitTo(double.NaN, double.PositiveInfinity);

            Assert.Equal(0, axis.Range.Min);
            Assert.Equal(1, axis.Range.Max);
        }

        [Fact]
        public void FitToShouldWidenAFlatRange()
        {
            var axis = new ColorAxis();

            axis.FitTo(3, 3);

            Assert.True(axis.Range.Size > 0);
            Assert.InRange(axis.Normalize(3), (0.5) - (1e-9), (0.5) + (1e-9));
        }

        [Fact]
        public void NormalizeShouldClampAndKeepNaN()
        {
            var axis = new ColorAxis { Range = new FRange(0, 10) };

            Assert.Equal(0, axis.Normalize(-5));
            Assert.InRange(axis.Normalize(5), (0.5) - (1e-9), (0.5) + (1e-9));
            Assert.Equal(1, axis.Normalize(50));
            Assert.True(double.IsNaN(axis.Normalize(double.NaN)));
        }

        [Fact]
        public void GetColorShouldReturnNoDataColorForNaN()
        {
            var axis = new ColorAxis { NoDataColor = new ColorRgba(1, 2, 3, 4) };

            var color = axis.GetColor(double.NaN);

            Assert.Equal(1, color.R);
            Assert.Equal(4, color.A);
        }
    }
}
