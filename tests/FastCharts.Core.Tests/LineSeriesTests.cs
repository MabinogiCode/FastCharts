using System;

using FastCharts.Core.Primitives;
using FastCharts.Core.Series;


using Xunit;

namespace FastCharts.Core.Tests;

public class LineSeriesTests
{
    [Fact]
    public void LineSeriesShouldExposeDataAndRanges()
    {
        var points = new[]
        {
            new PointD(0, 10),
            new PointD(5, -5),
            new PointD(10, 20)
        };

        var s = new LineSeries(points) { StrokeThickness = 2 };

        Assert.False(s.IsEmpty);
        Assert.Equal(3, s.Data.Count);
        Assert.Equal(2, s.StrokeThickness);

        var xr = s.GetXRange();
        var yr = s.GetYRange();

        Assert.Equal(0, xr.Min);
        Assert.Equal(10, xr.Max);
        Assert.Equal(-5, yr.Min);
        Assert.Equal(20, yr.Max);
    }

    [Fact]
    public void LineSeriesWithNoPointsShouldBeEmptyAndZeroRanges()
    {
        var s = new LineSeries(Array.Empty<PointD>());
        Assert.True(s.IsEmpty);

        var xr = s.GetXRange();
        var yr = s.GetYRange();

        Assert.Equal(0, xr.Min);
        Assert.Equal(0, xr.Max);
        Assert.Equal(0, yr.Min);
        Assert.Equal(0, yr.Max);
    }
}
