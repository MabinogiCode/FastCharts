using FastCharts.Core.Primitives;
using FastCharts.Core.Series;


using Xunit;

namespace FastCharts.Core.Tests;

public class BarSeriesTests
{
    [Fact]
    public void GetWidthForUsesGlobalWidthWhenSet()
    {
        var s = new BarSeries(new[]
        {
            new BarPoint(0, 1),
            new BarPoint(1, 2),
            new BarPoint(2, 3),
        })
        { Width = 0.5 };

        Assert.Equal(0.5, s.GetWidthFor(0));
        Assert.Equal(0.5, s.GetWidthFor(1));
    }

    [Fact]
    public void GetWidthForInfersFromSpacingWhenNotSet()
    {
        var s = new BarSeries(new[]
        {
            new BarPoint(0, 1),
            new BarPoint(2, 2),
            new BarPoint(5, 3),
        });
        // min dx = 2 => width ~ 1.6
        Assert.InRange(s.GetWidthFor(1), (1.6) - (1e-6), (1.6) + (1e-6));
    }

    [Fact]
    public void GetRangesExpandsXByHalfBarAndYIncludesBaseline()
    {
        var s = new BarSeries(new[]
        {
            new BarPoint(10, 2),
            new BarPoint(20, -3)
        })
        { Baseline = 0 };
        var xr = s.GetXRange();
        var yr = s.GetYRange();

        Assert.True(xr.Min < 10);
        Assert.True(xr.Max > 20);
        Assert.True(yr.Min <= -3);
        Assert.True(yr.Max >= 2);
    }

    [Fact]
    public void GetAutoWidthMatchesInferredWidthAndIgnoresPointWidths()
    {
        var s = new BarSeries(new[]
        {
            new BarPoint(0, 1),
            new BarPoint(2, 2) { Width = 5 },
            new BarPoint(3, 3),
        });

        Assert.InRange(s.GetAutoWidth(), (0.8) - (1e-12), (0.8) + (1e-12));
        Assert.InRange(s.GetWidthFor(0), (0.8) - (1e-12), (0.8) + (1e-12));
        Assert.Equal(5, s.GetWidthFor(1));
    }
}
