using System.Linq;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;


using Xunit;

namespace FastCharts.Core.Tests.Series;

/// <summary>
/// Viewport-aware decimation: only the visible X window is resampled, so zooming into a
/// large series reveals every point instead of a coarse whole-series decimation.
/// </summary>
public class LineSeriesVisibleRenderDataTests
{
    [Fact]
    public void ZoomedWindowReturnsEveryVisiblePointPlusNeighbors()
    {
        // Arrange: 100k sorted points, X = index
        var series = new LineSeries(Enumerable.Range(0, 100_000).Select(i => new PointD(i, i % 7)));

        // Act: 200 points visible
        var data = series.GetRenderData(800, new FRange(1000, 1199));

        // Assert: [999, 1200] — one extra point on each side so lines reach the plot edges
        Assert.Equal(202, data.Count);
        Assert.Equal(999, data[0].X);
        Assert.Equal(1200, data[data.Count - 1].X);
    }

    [Fact]
    public void WideVisibleWindowIsStillDecimated()
    {
        // Arrange
        var series = new LineSeries(Enumerable.Range(0, 100_000).Select(i => new PointD(i, i % 7)));

        // Act
        var data = series.GetRenderData(800, new FRange(0, 50_000));

        // Assert: resampled, and only over the visible half
        Assert.True(data.Count <= 1600);
        Assert.True(data[data.Count - 1].X <= 50_001);
    }

    [Fact]
    public void UnsortedDataFallsBackToWholeSeries()
    {
        // Arrange: descending X
        var series = new LineSeries(Enumerable.Range(0, 10_000).Select(i => new PointD(10_000 - i, i)));

        // Act
        var data = series.GetRenderData(800, new FRange(100, 200));

        // Assert: decimated over everything (binary search impossible)
        Assert.Equal(10_000, data.Max(p => p.X));
        Assert.Equal(1, data.Min(p => p.X));
    }

    [Fact]
    public void SameWindowIsServedFromCache()
    {
        // Arrange
        var series = new LineSeries(Enumerable.Range(0, 100_000).Select(i => new PointD(i, i)));

        // Act
        var first = series.GetRenderData(800, new FRange(0, 60_000));
        var second = series.GetRenderData(800, new FRange(0, 60_000));

        // Assert
        Assert.Same(first, second);
    }

    [Fact]
    public void OutOfOrderAppendDisablesBinarySearch()
    {
        // Arrange
        var series = new LineSeries();
        series.AddPoints(new[] { new PointD(0, 0), new PointD(1, 1), new PointD(2, 2) });
        Assert.True(series.TryGetIndexRange(0.5, 1.5, out var start, out var end));
        Assert.Equal(1, start);
        Assert.Equal(2, end);

        // Act
        series.AddPoint(new PointD(-5, 0));

        // Assert
        Assert.False(series.TryGetIndexRange(0.5, 1.5, out _, out _));
    }

    [Fact]
    public void ClearRestoresBinarySearch()
    {
        // Arrange
        var series = new LineSeries(new[] { new PointD(3, 0), new PointD(1, 0) });
        Assert.False(series.TryGetIndexRange(0, 10, out _, out _));

        // Act
        series.Clear();
        series.AddPoints(new[] { new PointD(0, 0), new PointD(5, 0) });

        // Assert
        Assert.True(series.TryGetIndexRange(0, 10, out var start, out var end));
        Assert.Equal(2, (end - start));
    }

    [Fact]
    public void InvalidateCacheRechecksOrderingAfterDirectEdits()
    {
        // Arrange
        var series = new LineSeries(new[] { new PointD(0, 0), new PointD(1, 0), new PointD(2, 0) });
        Assert.True(series.TryGetIndexRange(0, 2, out _, out _));

        // Act: direct edit breaking the order, then the documented InvalidateCache call
        series.Data[0] = new PointD(10, 0);
        series.InvalidateCache();

        // Assert
        Assert.False(series.TryGetIndexRange(0, 2, out _, out _));
    }

    [Fact]
    public void GetXRangeOnSortedDataUsesEndpoints()
    {
        var series = new LineSeries(new[] { new PointD(-3, 5), new PointD(0, 1), new PointD(8, 2) });

        var range = series.GetXRange();

        Assert.Equal(-3, range.Min);
        Assert.Equal(8, range.Max);
    }
}
