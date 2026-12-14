using FastCharts.Core.Axes;
using FastCharts.Core.Axes.Ticks;
using FastCharts.Core.Formatting;
using FastCharts.Core.Primitives;
using FastCharts.Core.Scales;
using System;
using Xunit;

namespace FastCharts.Core.Tests.Axes
{
    /// <summary>
    /// Tests for LogarithmicAxis implementation (P1-AX-LOG)
    /// </summary>
    public class LogarithmicAxisTests
    {
        [Fact]
        public void LogarithmicAxisConstructorDefaultBase10InitializesCorrectly()
        {
            // Arrange & Act
            var axis = new LogarithmicAxis();

            // Assert
            Assert.Equal(10.0, axis.LogBase);
            Assert.Equal(1.0, axis.DataRange.Min);
            Assert.Equal(100.0, axis.DataRange.Max);
            Assert.Equal(1.0, axis.VisibleRange.Min);
            Assert.Equal(100.0, axis.VisibleRange.Max);
            Assert.IsType<LogarithmicTicker>(axis.Ticker);
            Assert.IsType<ScientificNumberFormatter>(axis.NumberFormatter);
        }

        [Fact]
        public void LogarithmicAxisConstructorCustomBaseInitializesCorrectly()
        {
            // Arrange & Act
            var axis = new LogarithmicAxis(2.0);

            // Assert
            Assert.Equal(2.0, axis.LogBase);
        }

        [Fact]
        public void LogarithmicAxisConstructorInvalidBaseThrowsException()
        {
            // Act & Assert
            Action act1 = () => new LogarithmicAxis(0);
            Action act2 = () => new LogarithmicAxis(-1);
            Action act3 = () => new LogarithmicAxis(1);

            Assert.Throws<ArgumentException>(act1);
            Assert.Throws<ArgumentException>(act2);
            Assert.Throws<ArgumentException>(act3);
        }

        [Fact]
        public void SetVisibleRangeValidPositiveValuesSetsCorrectly()
        {
            // Arrange
            var axis = new LogarithmicAxis();

            // Act
            axis.SetVisibleRange(10, 1000);

            // Assert
            Assert.Equal(10, axis.VisibleRange.Min);
            Assert.Equal(1000, axis.VisibleRange.Max);
        }

        [Fact]
        public void SetVisibleRangeNegativeValuesClampsToPositive()
        {
            // Arrange
            var axis = new LogarithmicAxis();

            // Act
            axis.SetVisibleRange(-10, 100);

            // Assert
            Assert.True(axis.VisibleRange.Min > 0);
            Assert.Equal(100, axis.VisibleRange.Max);
        }

        [Fact]
        public void SetVisibleRangeSwappedValuesAutoCorrects()
        {
            // Arrange
            var axis = new LogarithmicAxis();

            // Act
            axis.SetVisibleRange(1000, 10);

            // Assert
            Assert.Equal(10, axis.VisibleRange.Min);
            Assert.Equal(1000, axis.VisibleRange.Max);
        }

        [Fact]
        public void SetVisibleRangeEqualValuesExpands()
        {
            // Arrange
            var axis = new LogarithmicAxis();

            // Act
            axis.SetVisibleRange(100, 100);

            // Assert
            Assert.True(axis.VisibleRange.Max > axis.VisibleRange.Min);
        }

        [Fact]
        public void SetVisibleRangeByPowersValidPowersSetsCorrectly()
        {
            // Arrange
            var axis = new LogarithmicAxis(); // Base 10

            // Act
            axis.SetVisibleRangeByPowers(0, 3); // 10^0 to 10^3 = 1 to 1000

            // Assert
            Assert.InRange(axis.VisibleRange.Min, (1) - (1e-10), (1) + (1e-10));
            Assert.InRange(axis.VisibleRange.Max, (1000) - (1e-10), (1000) + (1e-10));
        }

        [Fact]
        public void GetVisibleRangePowersReturnsCorrectPowers()
        {
            // Arrange
            var axis = new LogarithmicAxis();
            axis.SetVisibleRange(1, 1000);

            // Act
            var (minPower, maxPower) = axis.GetVisibleRangePowers();

            // Assert
            Assert.InRange(minPower, (0) - (1e-10), (0) + (1e-10)); // log10(1) = 0
            Assert.InRange(maxPower, (3) - (1e-10), (3) + (1e-10)); // log10(1000) = 3
        }

        [Fact]
        public void UpdateScaleCreatesCorrectLogarithmicScale()
        {
            // Arrange
            var axis = new LogarithmicAxis();
            axis.SetVisibleRange(1, 100);

            // Act
            axis.UpdateScale(0, 400); // 400 pixels

            // Assert
            Assert.IsType<LogarithmicScale>(axis.Scale);

            // Test scale conversion
            var scale = (LogarithmicScale)axis.Scale;
            Assert.InRange(scale.ToPixels(1), (0) - (1e-6), (0) + (1e-6));
            Assert.InRange(scale.ToPixels(100), (400) - (1e-6), (400) + (1e-6));
            Assert.InRange(scale.ToPixels(10), (200) - (1e-6), (200) + (1e-6)); // Middle in log space
        }

        [Fact]
        public void IsValidValuePositiveValuesReturnsTrue()
        {
            // Act & Assert
            Assert.True(LogarithmicAxis.IsValidValue(1.0));
            Assert.True(LogarithmicAxis.IsValidValue(0.001));
            Assert.True(LogarithmicAxis.IsValidValue(1000000));
        }

        [Fact]
        public void IsValidValueInvalidValuesReturnsFalse()
        {
            // Act & Assert
            Assert.False(LogarithmicAxis.IsValidValue(0));
            Assert.False(LogarithmicAxis.IsValidValue(-1));
            Assert.False(LogarithmicAxis.IsValidValue(double.NaN));
            Assert.False(LogarithmicAxis.IsValidValue(double.PositiveInfinity));
            Assert.False(LogarithmicAxis.IsValidValue(double.NegativeInfinity));
        }

        [Fact]
        public void ClampValueInvalidValuesClampsToMinimum()
        {
            // Act & Assert
            Assert.True(LogarithmicAxis.ClampValue(-10) > 0);
            Assert.True(LogarithmicAxis.ClampValue(0) > 0);
            Assert.True(LogarithmicAxis.ClampValue(double.NaN) > 0);
            Assert.Equal(10, LogarithmicAxis.ClampValue(10)); // Valid value unchanged
        }
    }
}