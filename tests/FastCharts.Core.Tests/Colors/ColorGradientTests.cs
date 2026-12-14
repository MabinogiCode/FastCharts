using System;
using FastCharts.Core.Colors;
using FastCharts.Core.Primitives;
using Xunit;

namespace FastCharts.Core.Tests.Colors
{
    public class ColorGradientTests
    {
        private static ColorGradient BlackToWhite()
        {
            return new ColorGradient(new[]
            {
                new ColorStop(1.0, new ColorRgba(255, 255, 255)),
                new ColorStop(0.0, new ColorRgba(0, 0, 0))
            });
        }

        [Fact]
        public void GradientShouldInterpolateLinearlyBetweenUnsortedStops()
        {
            var color = BlackToWhite().GetColor(0.5);

            Assert.InRange(color.R, 127, 128);
            Assert.Equal(color.R, color.G);
        }

        [Theory]
        [InlineData(-5.0, 0)]
        [InlineData(0.0, 0)]
        [InlineData(1.0, 255)]
        [InlineData(42.0, 255)]
        [InlineData(double.NaN, 0)]
        public void GradientShouldClampOutOfRangePositions(double t, int expectedRed)
        {
            Assert.Equal((byte)expectedRed, BlackToWhite().GetColor(t).R);
        }

        [Fact]
        public void GradientShouldRejectFewerThanTwoStops()
        {
            Action act = () => new ColorGradient(new[] { new ColorStop(0, new ColorRgba(0, 0, 0)) });

            Assert.Throws<ArgumentException>(act);
        }

        [Fact]
        public void PresetGradientsShouldCoverTheWholeRange()
        {
            Assert.NotEqual(ColorGradients.Viridis.GetColor(1), ColorGradients.Viridis.GetColor(0));
            Assert.Equal(221, ColorGradients.CoolWarm.GetColor(0.5).R);
            Assert.Equal(2, ColorGradients.Grayscale.StopCount);
            Assert.Equal(255, ColorGradients.Heat.GetColor(1).B);
        }
    }
}
