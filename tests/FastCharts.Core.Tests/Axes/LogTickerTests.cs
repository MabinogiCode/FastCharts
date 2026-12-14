using FastCharts.Core.Axes.Ticks;
using FastCharts.Core.Primitives;
using System;
using System.Linq;
using Xunit;

namespace FastCharts.Core.Tests.Axes
{
    /// <summary>
    /// Tests for LogTicker implementation
    /// </summary>
    public class LogTickerTests
    {
        [Fact]
        public void LogTickerConstructorDefaultBase10InitializesCorrectly()
        {
            // Arrange & Act
            var ticker = new LogarithmicTicker();

            // Assert
            Assert.Equal(10.0, ticker.LogBase);
        }

        [Fact]
        public void LogTickerConstructorInvalidBaseThrowsException()
        {
            // Act & Assert
            Action act = () => new LogarithmicTicker(0);
            Assert.Throws<ArgumentException>(act);
        }

        [Fact]
        public void GetTicksValidRangeReturnsCorrectTicks()
        {
            // Arrange
            var ticker = new LogarithmicTicker();
            var range = new FRange(1, 1000); // 10^0 to 10^3

            // Act
            var ticks = ticker.GetTicks(range, 1);

            // Assert
            Assert.NotEmpty(ticks);
            Assert.Contains(1, ticks);    // 10^0
            Assert.Contains(10, ticks);   // 10^1
            Assert.Contains(100, ticks);  // 10^2
            Assert.Contains(1000, ticks); // 10^3
            Assert.Equal(ticks.OrderBy(t => t), ticks);
        }

        [Fact]
        public void GetTicksLargeRangeLimitsDensity()
        {
            // Arrange
            var ticker = new LogarithmicTicker();
            var range = new FRange(1e-10, 1e10); // 20 decades

            // Act
            var ticks = ticker.GetTicks(range, 1);

            // Assert
            Assert.NotEmpty(ticks);
            Assert.True(ticks.Count <= 15); // Should limit density
        }

        [Fact]
        public void GetTicksInvalidRangeReturnsEmpty()
        {
            // Arrange
            var ticker = new LogarithmicTicker();

            // Act & Assert
            Assert.Empty(ticker.GetTicks(new FRange(-1, 10), 1)); // Negative min
            Assert.Empty(ticker.GetTicks(new FRange(0, 10), 1));  // Zero min
            Assert.Empty(ticker.GetTicks(new FRange(10, 1), 1));  // Inverted range
        }

        [Fact]
        public void GetMinorTicksValidMajorTicksReturnsIntermediateValues()
        {
            // Arrange
            var ticker = new LogarithmicTicker();
            var range = new FRange(1, 100);
            var majorTicks = new[] { 1.0, 10.0, 100.0 };

            // Act
            var minorTicks = ticker.GetMinorTicks(range, majorTicks);

            // Assert
            Assert.NotEmpty(minorTicks);
            Assert.Contains(2, minorTicks);  // 2 × 10^0
            Assert.Contains(5, minorTicks);  // 5 × 10^0
            Assert.Contains(20, minorTicks); // 2 × 10^1
            Assert.Contains(50, minorTicks); // 5 × 10^1
            Assert.All(majorTicks, m => Assert.DoesNotContain(m, minorTicks)); // Should not duplicate major ticks
            Assert.Equal(minorTicks.OrderBy(t => t), minorTicks);
        }

        [Fact]
        public void GetMinorTicksBase2ReturnsAppropriateMinors()
        {
            // Arrange
            var ticker = new LogarithmicTicker(2.0);
            var range = new FRange(1, 8);
            var majorTicks = new[] { 1.0, 2.0, 4.0, 8.0 };

            // Act
            var minorTicks = ticker.GetMinorTicks(range, majorTicks);

            // Assert
            Assert.NotEmpty(minorTicks);
            Assert.Contains(1.5, minorTicks); // Between 1 and 2
            Assert.Contains(3.0, minorTicks); // Between 2 and 4
            Assert.Contains(6.0, minorTicks); // Between 4 and 8
        }
    }
}