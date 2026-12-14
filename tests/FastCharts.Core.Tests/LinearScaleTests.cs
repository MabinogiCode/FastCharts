using FastCharts.Core.Scales;


using Xunit;

namespace FastCharts.Core.Tests;

public class LinearScaleTests
{
    [Fact]
    public void ToPixelsShouldMapDataLinearly()
    {
        var s = new LinearScale(dataMin: 0, dataMax: 100, pixelMin: 0, pixelMax: 200);

        Assert.Equal(0, s.ToPixels(0));
        Assert.Equal(100, s.ToPixels(50));
        Assert.Equal(200, s.ToPixels(100));
    }

    [Fact]
    public void FromPixelsShouldInvertMapping()
    {
        var s = new LinearScale(0, 100, 0, 200);

        Assert.Equal(0, s.FromPixels(0));
        Assert.Equal(50, s.FromPixels(100));
        Assert.Equal(100, s.FromPixels(200));
    }
}
