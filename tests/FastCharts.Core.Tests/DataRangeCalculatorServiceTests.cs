using System;
using System.Collections.Generic;
using System.Linq;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using FastCharts.Core.Services;
using Xunit;

namespace FastCharts.Core.Tests
{
    /// <summary>
    /// Tests for data range calculator service
    /// </summary>
    public class DataRangeCalculatorServiceTests
    {
        private readonly DataRangeCalculatorService _service;

        public DataRangeCalculatorServiceTests()
        {
            _service = new DataRangeCalculatorService();
        }

        [Fact]
        public void CalculateDataRangesWithNullSeriesReturnsEmptyResult()
        {
            // Act
            var result = _service.CalculateDataRanges(null!);

            // Assert
            Assert.False(result.HasData);
            Assert.False(result.HasX);
            Assert.False(result.HasPrimary);
            Assert.False(result.HasSecondary);
        }

        [Fact]
        public void CalculateDataRangesWithEmptySeriesReturnsEmptyResult()
        {
            // Arrange
            var series = new List<SeriesBase>();

            // Act
            var result = _service.CalculateDataRanges(series);

            // Assert
            Assert.False(result.HasData);
        }

        [Fact]
        public void CalculateDataRangesWithInvisibleSeriesReturnsEmptyResult()
        {
            // Arrange
            var series = new List<SeriesBase>
            {
                new LineSeries(new[] { new PointD(1, 1) }) { IsVisible = false }
            };

            // Act
            var result = _service.CalculateDataRanges(series);

            // Assert
            Assert.False(result.HasData);
        }

        [Fact]
        public void CalculateDataRangesWithValidLineSeriesReturnsCorrectRanges()
        {
            // Arrange
            var series = new List<SeriesBase>
            {
                new LineSeries(new[]
                {
                    new PointD(0, 10),
                    new PointD(5, 20),
                    new PointD(10, 15)
                })
            };

            // Act
            var result = _service.CalculateDataRanges(series);

            // Assert
            Assert.True(result.HasData);
            Assert.True(result.HasX);
            Assert.True(result.HasPrimary);
            Assert.Equal(0, result.XRange.Min);
            Assert.Equal(10, result.XRange.Max);
            Assert.Equal(10, result.PrimaryYRange.Min);
            Assert.Equal(20, result.PrimaryYRange.Max);
        }

        [Theory]
        [InlineData(5.0, 5.0, 4.5, 5.5)] // Same value must be expanded
        [InlineData(0.0, 10.0, 0.0, 10.0)] // Normal range
        public void CalculateDataRangesHandlesEqualMinMaxValues(double min, double max, double expectedMin, double expectedMax)
        {
            // Arrange
            var series = new List<SeriesBase>
            {
                new LineSeries(new[]
                {
                    new PointD(0, min),
                    new PointD(1, max)
                })
            };

            // Act
            var result = _service.CalculateDataRanges(series);

            // Assert
            Assert.True(result.HasData);
            Assert.Equal(expectedMin, result.PrimaryYRange.Min);
            Assert.Equal(expectedMax, result.PrimaryYRange.Max);
        }

        [Fact]
        public void CalculateDataRangesWithMultipleSeriesAggregatesCorrectly()
        {
            // Arrange
            var series = new List<SeriesBase>
            {
                new LineSeries(new[]
                {
                    new PointD(0, 10),
                    new PointD(5, 20)
                }),
                new LineSeries(new[]
                {
                    new PointD(3, 5),
                    new PointD(8, 25)
                })
            };

            // Act
            var result = _service.CalculateDataRanges(series);

            // Assert
            Assert.True(result.HasData);
            Assert.Equal(0, result.XRange.Min); // Min of all series
            Assert.Equal(8, result.XRange.Max); // Max of all series
            Assert.Equal(5, result.PrimaryYRange.Min); // Min of all series
            Assert.Equal(25, result.PrimaryYRange.Max); // Max of all series
        }
    }
}