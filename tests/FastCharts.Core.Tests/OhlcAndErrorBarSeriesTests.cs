using FastCharts.Core.Series;


using Xunit;

namespace FastCharts.Core.Tests;

public class OhlcAndErrorBarSeriesTests
{
    [Fact]
    public void OhlcSeriesRangesShouldUseHighLowAndPadX()
    {
        var s = new OhlcSeries(new[]
        {
            new OhlcPoint(10, 5, 9, 4, 6),
            new OhlcPoint(20, 6, 11, 5, 7)
        });
        var xr = s.GetXRange();
        var yr = s.GetYRange();
        Assert.True(xr.Min < 10);
        Assert.True(xr.Max > 20);
        Assert.Equal(4, yr.Min);
        Assert.Equal(11, yr.Max);
    }

    [Fact]
    public void ErrorBarSeriesRangesShouldIncludeCapWidthAndErrors()
    {
        var s = new ErrorBarSeries(new[]
        {
            new ErrorBarPoint(0, 10, 2, 1),
            new ErrorBarPoint(10, 20, 3, 2)
        });
        var xr = s.GetXRange();
        var yr = s.GetYRange();
        Assert.True(xr.Min < 0);
        Assert.True(xr.Max > 10);
        Assert.Equal(10 - 1, yr.Min);
        Assert.Equal(20 + 3, yr.Max);
    }
}
