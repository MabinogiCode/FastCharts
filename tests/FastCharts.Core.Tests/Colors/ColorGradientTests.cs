using System;
using FastCharts.Core.Colors;
using FastCharts.Core.Primitives;
using FluentAssertions;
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

            color.R.Should().BeInRange(127, 128);
            color.G.Should().Be(color.R);
        }

        [Theory]
        [InlineData(-5.0, 0)]
        [InlineData(0.0, 0)]
        [InlineData(1.0, 255)]
        [InlineData(42.0, 255)]
        [InlineData(double.NaN, 0)]
        public void GradientShouldClampOutOfRangePositions(double t, int expectedRed)
        {
            BlackToWhite().GetColor(t).R.Should().Be((byte)expectedRed);
        }

        [Fact]
        public void GradientShouldRejectFewerThanTwoStops()
        {
            Action act = () => new ColorGradient(new[] { new ColorStop(0, new ColorRgba(0, 0, 0)) });

            act.Should().Throw<ArgumentException>();
        }

        [Fact]
        public void PresetGradientsShouldCoverTheWholeRange()
        {
            ColorGradients.Viridis.GetColor(0).Should().NotBe(ColorGradients.Viridis.GetColor(1));
            ColorGradients.CoolWarm.GetColor(0.5).R.Should().Be(221);
            ColorGradients.Grayscale.StopCount.Should().Be(2);
            ColorGradients.Heat.GetColor(1).B.Should().Be(255);
        }
    }
}
