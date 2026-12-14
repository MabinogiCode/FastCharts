using FastCharts.Core.Series;


using Xunit;

namespace FastCharts.Core.Tests;

public class StackedBarSeriesTests
{
    private static readonly StackedBarPoint[] SampleA = new[]
    {
        new StackedBarPoint(0, new[]{ 1.0, 2.0, -0.5 }),
        new StackedBarPoint(1, new[]{ 0.5, -1.5, 3.0 }),
    };
    private static readonly StackedBarPoint[] SampleB = new[]
    {
        new StackedBarPoint(10, new[]{ 1.0, 2.0 }),
        new StackedBarPoint(20, new[]{ -1.0, 1.0 })
    };
    [Fact]
    public void GetYRangeShouldSumPositiveAndNegativeStacksRelativeToBaseline()
    {
        var s = new StackedBarSeries(SampleA) { Baseline = 0 };

        var yr = s.GetYRange();
        Assert.True(yr.Min <= -1.5);
        Assert.True(yr.Max >= 3.0);
    }

    [Fact]
    public void GetXRangeShouldExpandByHalfWidth()
    {
        var s = new StackedBarSeries(SampleB);

        var xr = s.GetXRange();
        Assert.True(xr.Min < 10);
        Assert.True(xr.Max > 20);
    }
}
