using FastCharts.Core.Primitives;
using FastCharts.Core.Scales;
using System;
using Xunit;

namespace FastCharts.Core.Tests.Axes
{
    /// <summary>
    /// Tests for LogScale implementation
    /// </summary>
    public class LogScaleTests
    {
        [Fact]
        public void LogScaleConstructorValidParametersInitializesCorrectly()
        {
            // Arrange & Act
            var scale = new LogarithmicScale(1, 100, 0, 400, 10);

            // Assert
            Assert.Equal(10, scale.LogBase);
        }

        [Fact]
        public void LogScaleConstructorInvalidParametersThrowsException()
        {
            // Act & Assert
            Action act1 = () => new LogarithmicScale(0, 100, 0, 400); // Zero min
            Action act2 = () => new LogarithmicScale(-1, 100, 0, 400); // Negative min
            Action act3 = () => new LogarithmicScale(1, 100, 0, 400, 1); // Base == 1
            Action act4 = () => new LogarithmicScale(1, 100, 0, 400, 0); // Invalid base

            Assert.Throws<ArgumentException>(act1);
            Assert.Throws<ArgumentException>(act2);
            Assert.Throws<ArgumentException>(act3);
            Assert.Throws<ArgumentException>(act4);
        }

        [Fact]
        public void ToPixelsValidValuesReturnsCorrectPixels()
        {
            // Arrange
            var scale = new LogarithmicScale(1, 100, 0, 400, 10);

            // Act & Assert
            Assert.InRange(scale.ToPixels(1), (0) - (1e-6), (0) + (1e-6));
            Assert.InRange(scale.ToPixels(100), (400) - (1e-6), (400) + (1e-6));
            Assert.InRange(scale.ToPixels(10), (200) - (1e-6), (200) + (1e-6)); // log10(10) is halfway between log10(1) and log10(100)
        }

        [Fact]
        public void ToPixelsInvalidValuesHandlesGracefully()
        {
            // Arrange
            var scale = new LogarithmicScale(1, 100, 0, 400, 10);

            // Act & Assert
            Assert.Equal(double.NaN, scale.ToPixels(double.NaN));
            Assert.InRange(scale.ToPixels(-1), (0) - (1e-6), (0) + (1e-6)); // Clamped to min
            Assert.InRange(scale.ToPixels(0), (0) - (1e-6), (0) + (1e-6)); // Clamped to min
        }

        [Fact]
        public void FromPixelsValidPixelsReturnsCorrectValues()
        {
            // Arrange
            var scale = new LogarithmicScale(1, 100, 0, 400, 10);

            // Act & Assert
            Assert.InRange(scale.FromPixels(0), (1) - (1e-6), (1) + (1e-6));
            Assert.InRange(scale.FromPixels(400), (100) - (1e-6), (100) + (1e-6));
            Assert.InRange(scale.FromPixels(200), (10) - (1e-6), (10) + (1e-6));
        }

        [Fact]
        public void RoundTripToPixelsFromPixelsMaintainsAccuracy()
        {
            // Arrange
            var scale = new LogarithmicScale(1, 1000, 0, 600, 10);
            var testValues = new[] { 1, 2, 5, 10, 20, 50, 100, 200, 500, 1000 };

            foreach (var value in testValues)
            {
                // Act
                var pixels = scale.ToPixels(value);
                var backToValue = scale.FromPixels(pixels);

                // Assert
                Assert.InRange(backToValue, (value) - (value * 1e-10), (value) + (value * 1e-10));
            }
        }
    }
}