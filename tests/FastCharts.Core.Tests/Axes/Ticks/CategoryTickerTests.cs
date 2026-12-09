using System.Collections.Generic;
using FastCharts.Core.Axes.Ticks;
using FastCharts.Core.Primitives;
using Xunit;

namespace FastCharts.Core.Tests.Axes.Ticks
{
    /// <summary>
    /// Tests for CategoryTicker implementation
    /// </summary>
    public class CategoryTickerTests
    {
        [Fact]
        public void CategoryTickerConstructorWithCategoriesInitializesCorrectly()
        {
            // Arrange
            var categories = new List<string> { "A", "B", "C" };

            // Act
            var ticker = new CategoryTicker(categories);

            // Assert
            Assert.NotNull(ticker);
        }

        [Fact]
        public void CategoryTickerConstructorWithNullHandlesGracefully()
        {
            // Arrange & Act
            var ticker = new CategoryTicker((List<string>?)null);

            // Assert
            Assert.NotNull(ticker);
            var ticks = ticker.GetTicks(new FRange(0, 1), 1.0);
            Assert.Empty(ticks);
        }

        [Fact]
        public void CategoryTickerGetTicksWithValidRangeReturnsCorrectTicks()
        {
            // Arrange
            var categories = new List<string> { "Jan", "Feb", "Mar", "Apr", "May" };
            var ticker = new CategoryTicker(categories);

            // Act
            var ticks = ticker.GetTicks(new FRange(0, 4), 1.0);

            // Assert
            Assert.Equal(5, ticks.Count);
            Assert.Contains(0.0, ticks);
            Assert.Contains(1.0, ticks);
            Assert.Contains(2.0, ticks);
            Assert.Contains(3.0, ticks);
            Assert.Contains(4.0, ticks);
        }

        [Fact]
        public void CategoryTickerGetTicksWithPartialRangeReturnsVisibleTicks()
        {
            // Arrange
            var categories = new List<string> { "A", "B", "C", "D", "E" };
            var ticker = new CategoryTicker(categories);

            // Act
            var ticks = ticker.GetTicks(new FRange(1.5, 3.5), 1.0);

            // Assert
            Assert.Equal(2, ticks.Count);
            Assert.Contains(2.0, ticks);
            Assert.Contains(3.0, ticks);
        }

        [Fact]
        public void CategoryTickerGetTicksWithCustomSpacingReturnsCorrectPositions()
        {
            // Arrange
            var categories = new List<string> { "X", "Y", "Z" };
            var ticker = new CategoryTicker(categories, 2.0);

            // Act
            var ticks = ticker.GetTicks(new FRange(0, 4), 1.0);

            // Assert
            Assert.Equal(3, ticks.Count);
            Assert.Contains(0.0, ticks);
            Assert.Contains(2.0, ticks);
            Assert.Contains(4.0, ticks);
        }

        [Fact]
        public void CategoryTickerGetTicksWithEmptyCategoriesReturnsEmpty()
        {
            // Arrange
            var categories = new List<string>();
            var ticker = new CategoryTicker(categories);

            // Act
            var ticks = ticker.GetTicks(new FRange(0, 10), 1.0);

            // Assert
            Assert.Empty(ticks);
        }

        [Fact]
        public void CategoryTickerGetTicksWithZeroRangeReturnsEmpty()
        {
            // Arrange
            var categories = new List<string> { "A", "B", "C" };
            var ticker = new CategoryTicker(categories);

            // Act
            var ticks = ticker.GetTicks(new FRange(5, 5), 1.0);

            // Assert
            Assert.Empty(ticks);
        }

        [Fact]
        public void CategoryTickerGetTicksWithNegativeRangeHandlesCorrectly()
        {
            // Arrange
            var categories = new List<string> { "A", "B", "C" };
            var ticker = new CategoryTicker(categories);

            // Act
            var ticks = ticker.GetTicks(new FRange(-2, -1), 1.0);

            // Assert
            Assert.Empty(ticks); // No categories in negative range
        }

        [Fact]
        public void CategoryTickerGetTicksWithRangeExceedingCategoriesReturnsOnlyValidTicks()
        {
            // Arrange
            var categories = new List<string> { "First", "Second" };
            var ticker = new CategoryTicker(categories);

            // Act
            var ticks = ticker.GetTicks(new FRange(0, 10), 1.0);

            // Assert
            Assert.Equal(2, ticks.Count);
            Assert.Contains(0.0, ticks);
            Assert.Contains(1.0, ticks);
        }

        [Fact]
        public void CategoryTickerGetMinorTicksReturnsEmpty()
        {
            // Arrange
            var categories = new List<string> { "A", "B", "C" };
            var ticker = new CategoryTicker(categories);
            var majorTicks = new List<double> { 0.0, 1.0, 2.0 };

            // Act
            var minorTicks = ticker.GetMinorTicks(new FRange(0, 2), majorTicks);

            // Assert
            Assert.Empty(minorTicks);
        }

        [Theory]
        [InlineData(0.1)]
        [InlineData(0.5)]
        [InlineData(1.0)]
        [InlineData(2.0)]
        [InlineData(5.0)]
        public void CategoryTickerConstructorWithDifferentSpacingsHandlesCorrectly(double spacing)
        {
            // Arrange
            var categories = new List<string> { "A", "B" };

            // Act
            var ticker = new CategoryTicker(categories, spacing);
            var ticks = ticker.GetTicks(new FRange(0, spacing * 2), 1.0);

            // Assert
            Assert.Equal(2, ticks.Count);
            Assert.Contains(0.0, ticks);
            Assert.Contains(spacing, ticks);
        }

        [Fact]
        public void CategoryTickerConstructorWithZeroSpacingUsesMinimumSpacing()
        {
            // Arrange
            var categories = new List<string> { "A", "B" };

            // Act
            var ticker = new CategoryTicker(categories, 0.0);
            var ticks = ticker.GetTicks(new FRange(0, 1), 1.0);

            // Assert
            // Should use minimum spacing (0.1) instead of 0
            Assert.NotEmpty(ticks);
        }

        [Fact]
        public void CategoryTickerConstructorWithNegativeSpacingUsesMinimumSpacing()
        {
            // Arrange
            var categories = new List<string> { "A", "B" };

            // Act
            var ticker = new CategoryTicker(categories, -1.0);
            var ticks = ticker.GetTicks(new FRange(0, 1), 1.0);

            // Assert
            // Should use minimum spacing (0.1) instead of negative value
            Assert.NotEmpty(ticks);
        }
    }
}