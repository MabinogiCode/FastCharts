using FastCharts.Core.Primitives;
using FastCharts.Core.Series;


using Xunit;

namespace FastCharts.Core.Tests;

public class ChartModelTests
{
    [Fact]
    public void ChartModelShouldStartWithDefaultAxesAndViewport()
    {
        var m = new ChartModel();
        Assert.Equal(2, m.Axes.Count);
        Assert.Empty(m.Series);
        Assert.Equal(1, m.Viewport.X.Size);
        Assert.Equal(1, m.Viewport.Y.Size);
    }

    [Fact]
    public void AutoFitShouldUpdateDataRangesAndViewport()
    {
        var m = new ChartModel();
        m.AddSeries(new LineSeries(new[]
        {
            new PointD(0, 0),
            new PointD(10, 20)
        }));

        Assert.Equal(0, m.XAxis.DataRange.Min);
        Assert.Equal(10, m.XAxis.DataRange.Max);
        Assert.Equal(0, m.YAxis.DataRange.Min);
        Assert.Equal(20, m.YAxis.DataRange.Max);

        Assert.Equal(0, m.Viewport.X.Min);
        Assert.Equal(10, m.Viewport.X.Max);
        Assert.Equal(0, m.Viewport.Y.Min);
        Assert.Equal(20, m.Viewport.Y.Max);
    }

    [Fact]
    public void UpdateScalesShouldMapX0To0AndX100ToWidth()
    {
        var m = new ChartModel();
        m.AddSeries(new LineSeries(new[] { new PointD(0, 0), new PointD(100, 100) }));
        m.UpdateScales(widthPx: 200, heightPx: 100);

        Assert.Equal(0, m.XAxis.Scale.ToPixels(0));
        Assert.Equal(200, m.XAxis.Scale.ToPixels(100));
    }
}
