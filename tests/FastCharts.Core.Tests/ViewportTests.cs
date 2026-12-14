using FastCharts.Core.Interactivity;
using FastCharts.Core.Primitives;


using Xunit;

namespace FastCharts.Core.Tests;

public class ViewportTests
{
    [Fact]
    public void PanShouldShiftBothAxesByGivenDelta()
    {
        var vp = new Viewport(new FRange(0, 10), new FRange(0, 5));

        vp.Pan(dxData: 2, dyData: -1);

        Assert.Equal(2, vp.X.Min);
        Assert.Equal(12, vp.X.Max);
        Assert.Equal(-1, vp.Y.Min);
        Assert.Equal(4, vp.Y.Max);
    }

    [Fact]
    public void ZoomShouldContractAroundPivotWhenScaleGreaterThan1()
    {
        var vp = new Viewport(new FRange(0, 10), new FRange(0, 10));
        var pivot = new PointD(5, 5);

        vp.Zoom(scaleX: 2, scaleY: 2, pivotData: pivot);

        Assert.Equal(2.5, vp.X.Min);
        Assert.Equal(7.5, vp.X.Max);
        Assert.Equal(2.5, vp.Y.Min);
        Assert.Equal(7.5, vp.Y.Max);
    }

    [Fact]
    public void ZoomShouldExpandAroundPivotWhenScaleBetween0And1()
    {
        var vp = new Viewport(new FRange(0, 10), new FRange(0, 10));
        var pivot = new PointD(5, 5);

        vp.Zoom(scaleX: 0.5, scaleY: 0.5, pivotData: pivot);

        Assert.Equal(-5, vp.X.Min);
        Assert.Equal(15, vp.X.Max);
        Assert.Equal(-5, vp.Y.Min);
        Assert.Equal(15, vp.Y.Max);
    }
}
