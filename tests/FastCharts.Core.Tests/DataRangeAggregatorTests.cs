using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using FastCharts.Core.Utilities;
using Xunit;

namespace FastCharts.Core.Tests;

/// <summary>
/// Tests for DataRangeAggregator to ensure the Result struct extraction didn't break functionality.
/// </summary>
public class DataRangeAggregatorTests
{
    [Fact]
    public void AggregateWithEmptyCollectionReturnsEmptyResult()
    {
        // Arrange
        var emptySeries = new SeriesBase[0];

        // Act
        var result = DataRangeAggregator.Aggregate(emptySeries);

        // Assert
        Assert.False(result.HasX);
        Assert.False(result.HasPrimary);
        Assert.False(result.HasSecondary);
    }

    [Fact]
    public void AggregateWithSingleLineSeriesReturnsCorrectRanges()
    {
        // Arrange
        var points = new[] { new PointD(1, 10), new PointD(2, 20), new PointD(3, 5) };
        var series = new LineSeries(points)
        {
            IsVisible = true,
            YAxisIndex = 0 // Primary axis
        };

        // Act
        var result = DataRangeAggregator.Aggregate(new[] { series });

        // Assert
        Assert.True(result.HasX);
        Assert.True(result.HasPrimary);
        Assert.False(result.HasSecondary);
        Assert.Equal(1, result.XMin);
        Assert.Equal(3, result.XMax);
        Assert.Equal(5, result.PrimaryYMin);
        Assert.Equal(20, result.PrimaryYMax);
    }

    [Fact]
    public void AggregateWithSecondaryAxisSeriesReturnsSecondaryRanges()
    {
        // Arrange
        var points = new[] { new PointD(1, 100), new PointD(2, 200) };
        var series = new LineSeries(points)
        {
            IsVisible = true,
            YAxisIndex = 1 // Secondary axis
        };

        // Act
        var result = DataRangeAggregator.Aggregate(new[] { series });

        // Assert
        Assert.True(result.HasX);
        Assert.False(result.HasPrimary);
        Assert.True(result.HasSecondary);
        Assert.Equal(1, result.XMin);
        Assert.Equal(2, result.XMax);
        Assert.Equal(100, result.SecondaryYMin);
        Assert.Equal(200, result.SecondaryYMax);
    }

    [Fact]
    public void AggregateWithMixedSeriesAggregatesCorrectly()
    {
        // Arrange
        var primarySeries = new LineSeries(new[] { new PointD(1, 10), new PointD(4, 40) })
        {
            IsVisible = true,
            YAxisIndex = 0
        };
        var secondarySeries = new LineSeries(new[] { new PointD(2, 100), new PointD(3, 300) })
        {
            IsVisible = true,
            YAxisIndex = 1
        };

        // Act
        var result = DataRangeAggregator.Aggregate(new[] { primarySeries, secondarySeries });

        // Assert
        Assert.True(result.HasX);
        Assert.True(result.HasPrimary);
        Assert.True(result.HasSecondary);
        Assert.Equal(1, result.XMin);
        Assert.Equal(4, result.XMax);
        Assert.Equal(10, result.PrimaryYMin);
        Assert.Equal(40, result.PrimaryYMax);
        Assert.Equal(100, result.SecondaryYMin);
        Assert.Equal(300, result.SecondaryYMax);
    }

    [Fact]
    public void AggregateWithInvisibleSeriesIgnoresInvisibleSeries()
    {
        // Arrange
        var visibleSeries = new LineSeries(new[] { new PointD(1, 10) })
        {
            IsVisible = true
        };
        var invisibleSeries = new LineSeries(new[] { new PointD(100, 1000) })
        {
            IsVisible = false
        };

        // Act
        var result = DataRangeAggregator.Aggregate(new[] { visibleSeries, invisibleSeries });

        // Assert
        Assert.True(result.HasX);
        Assert.Equal(1, result.XMin);
        Assert.Equal(1, result.XMax);
        Assert.Equal(10, result.PrimaryYMin);
        Assert.Equal(10, result.PrimaryYMax);
    }

    [Fact]
    public void DataRangeAggregatorResultConstructorSetsAllProperties()
    {
        // Act
        var result = new DataRangeAggregatorResult(
            hasX: true,
            hasPrimary: true,
            hasSecondary: false,
            xMin: 1.0,
            xMax: 10.0,
            yMin: 2.0,
            yMax: 20.0,
            y2Min: 0.0,
            y2Max: 0.0);

        // Assert
        Assert.True(result.HasX);
        Assert.True(result.HasPrimary);
        Assert.False(result.HasSecondary);
        Assert.Equal(1.0, result.XMin);
        Assert.Equal(10.0, result.XMax);
        Assert.Equal(2.0, result.PrimaryYMin);
        Assert.Equal(20.0, result.PrimaryYMax);
        Assert.Equal(0.0, result.SecondaryYMin);
        Assert.Equal(0.0, result.SecondaryYMax);
    }
}