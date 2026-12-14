using System;
using System.Collections.Specialized;
using System.Linq;
using FastCharts.Core;
using FastCharts.Core.Interaction;
using FastCharts.Core.Series;
using FastCharts.Core.Primitives;
using Xunit;

namespace FastCharts.Core.Tests;

/// <summary>
/// Tests validating proper resource management and IDisposable implementation of ChartModel
/// </summary>
public class ChartModelDisposableTests
{
    [Fact]
    public void ChartModelShouldImplementIDisposable()
    {
        // Arrange & Act
        var chartModel = new ChartModel();

        // Assert
        Assert.IsAssignableFrom<IDisposable>(chartModel);
    }

    [Fact]
    public void DisposeShouldUnsubscribeFromCollectionChanged()
    {
        // Arrange
        var chartModel = new ChartModel();

        // Hack to test: Replace Legend with a mock to count sync calls
        var originalLegend = chartModel.Legend;

        // Add a series to trigger initial sync
        var series = new LineSeries(new[] { new PointD(0, 0) });
        chartModel.AddSeries(series);

        // Get initial legend item count
        var initialItemCount = originalLegend.Items?.Count ?? 0;

        // Act - Dispose the chart model
        chartModel.Dispose();

        // Add another series after disposal
        var secondSeries = new LineSeries(new[] { new PointD(1, 1) }) { Title = "After Dispose" };
        chartModel.Series.Add(secondSeries); // Direct add to bypass AddSeries method

        // Assert - Dispose clears legend items and stops syncing on subsequent adds
        Assert.Equal(1, initialItemCount);
        var finalItemCount = originalLegend.Items?.Count ?? 0;
        Assert.Equal(0, finalItemCount);
    }

    [Fact]
    public void DisposeShouldBeIdempotent()
    {
        // Arrange
        var chartModel = new ChartModel();

        // Act - Call Dispose multiple times
        chartModel.Dispose();
        chartModel.Dispose();
        chartModel.Dispose();

        // Assert - Should not throw or cause issues
        Assert.Empty(chartModel.Series);
        Assert.Empty(chartModel.Behaviors);
    }

    [Fact]
    public void DisposeShouldClearCollections()
    {
        // Arrange
        var chartModel = new ChartModel();
        chartModel.AddSeries(new LineSeries(new[] { new PointD(0, 0) }));
        chartModel.Behaviors.Add(new TestBehavior());

        // Verify collections have items
        Assert.Single(chartModel.Series);
        Assert.Single(chartModel.Behaviors);

        // Act
        chartModel.Dispose();

        // Assert
        Assert.Empty(chartModel.Series);
        Assert.Empty(chartModel.Behaviors);
    }

    [Fact]
    public void DisposeShouldDisposeDisposableBehaviors()
    {
        // Arrange
        var chartModel = new ChartModel();
        var disposableBehavior = new DisposableTestBehavior();
        var nonDisposableBehavior = new TestBehavior();

        chartModel.Behaviors.Add(disposableBehavior);
        chartModel.Behaviors.Add(nonDisposableBehavior);

        Assert.False(disposableBehavior.IsDisposed);

        // Act
        chartModel.Dispose();

        // Assert
        Assert.True(disposableBehavior.IsDisposed);
    }

    [Fact]
    public void OnSeriesCollectionChangedShouldIgnoreEventsAfterDisposal()
    {
        // Arrange
        var chartModel = new ChartModel();
        var initialLegendItemCount = chartModel.Legend.Items?.Count ?? 0;

        // Act
        chartModel.Dispose();

        // Try to trigger the event handler after disposal
        chartModel.Series.Add(new LineSeries(new[] { new PointD(0, 0) }));

        // Assert - Legend should not have been updated
        var finalLegendItemCount = chartModel.Legend.Items?.Count ?? 0;
        Assert.Equal(initialLegendItemCount, finalLegendItemCount);
    }

    [Fact]
    public void ChartModelShouldStillFunctionAfterDisposal()
    {
        // Arrange
        var chartModel = new ChartModel();

        // Act
        chartModel.Dispose();

        // Assert - Basic properties should still work
        Assert.Null(Record.Exception(() => chartModel.UpdateScales(800, 600)));
        Assert.Null(Record.Exception(() => chartModel.AutoFitDataRange()));
        Assert.NotNull(chartModel.Theme);
        Assert.NotNull(chartModel.XAxis);
        Assert.NotNull(chartModel.YAxis);
    }

    [Fact]
    public void UsingStatementShouldProperlydDisposeChartModel()
    {
        // Arrange
        DisposableTestBehavior? behavior = null;

        // Act
        using (var chartModel = new ChartModel())
        {
            behavior = new DisposableTestBehavior();
            chartModel.Behaviors.Add(behavior);
            Assert.False(behavior.IsDisposed);
        } // Dispose called automatically here

        // Assert
        Assert.True(behavior.IsDisposed);
    }
}