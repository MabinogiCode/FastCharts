using System.Collections.Generic;
using FastCharts.Core.Primitives;
using FastCharts.Core.Utilities;
using Xunit;

namespace FastCharts.Core.Tests;

public class DataHelperTests
{
    [Fact]
    public void GetMinMaxWithSingleSelectorEmptyListShouldReturnZeros()
    {
        var data = new List<PointD>();

        var (min, max) = DataHelper.GetMinMax(data, p => p.X);

        Assert.Equal(0, min);
        Assert.Equal(0, max);
    }

    [Fact]
    public void GetMinMaxWithSingleSelectorNullListShouldReturnZeros()
    {
        List<PointD>? data = null;

        var (min, max) = DataHelper.GetMinMax(data!, p => p.X);

        Assert.Equal(0, min);
        Assert.Equal(0, max);
    }

    [Fact]
    public void GetMinMaxWithSingleSelectorSingleElementShouldReturnSameValue()
    {
        var data = new List<PointD> { new PointD(5.0, 10.0) };

        var (min, max) = DataHelper.GetMinMax(data, p => p.X);

        Assert.Equal(5.0, min);
        Assert.Equal(5.0, max);
    }

    [Fact]
    public void GetMinMaxWithSingleSelectorMultipleElementsShouldReturnCorrectMinMax()
    {
        var data = new List<PointD>
        {
            new PointD(3.0, 10.0),
            new PointD(1.0, 20.0),
            new PointD(5.0, 15.0),
            new PointD(2.0, 30.0)
        };

        var (minX, maxX) = DataHelper.GetMinMax(data, p => p.X);
        var (minY, maxY) = DataHelper.GetMinMax(data, p => p.Y);

        Assert.Equal(1.0, minX);
        Assert.Equal(5.0, maxX);
        Assert.Equal(10.0, minY);
        Assert.Equal(30.0, maxY);
    }

    [Fact]
    public void GetMinMaxWithSingleSelectorNegativeValuesShouldHandleCorrectly()
    {
        var data = new List<PointD>
        {
            new PointD(-5.0, -10.0),
            new PointD(-1.0, -20.0),
            new PointD(-3.0, -15.0)
        };

        var (minX, maxX) = DataHelper.GetMinMax(data, p => p.X);
        var (minY, maxY) = DataHelper.GetMinMax(data, p => p.Y);

        Assert.Equal(-5.0, minX);
        Assert.Equal(-1.0, maxX);
        Assert.Equal(-20.0, minY);
        Assert.Equal(-10.0, maxY);
    }

    [Fact]
    public void GetMinMaxWithDualSelectorsEmptyListShouldReturnZeros()
    {
        var data = new List<TestPoint>();

        var (min, max) = DataHelper.GetMinMax(data, p => p.Low, p => p.High);

        Assert.Equal(0, min);
        Assert.Equal(0, max);
    }

    [Fact]
    public void GetMinMaxWithDualSelectorsNullListShouldReturnZeros()
    {
        List<TestPoint>? data = null;

        var (min, max) = DataHelper.GetMinMax(data!, p => p.Low, p => p.High);

        Assert.Equal(0, min);
        Assert.Equal(0, max);
    }

    [Fact]
    public void GetMinMaxWithDualSelectorsSingleElementShouldReturnLowAndHigh()
    {
        var data = new List<TestPoint> { new TestPoint(5.0, 15.0) };

        var (min, max) = DataHelper.GetMinMax(data, p => p.Low, p => p.High);

        Assert.Equal(5.0, min);
        Assert.Equal(15.0, max);
    }

    [Fact]
    public void GetMinMaxWithDualSelectorsMultipleElementsShouldReturnCorrectMinMax()
    {
        var data = new List<TestPoint>
        {
            new TestPoint(10.0, 20.0),
            new TestPoint(5.0, 25.0),
            new TestPoint(8.0, 18.0),
            new TestPoint(12.0, 22.0)
        };

        var (min, max) = DataHelper.GetMinMax(data, p => p.Low, p => p.High);

        Assert.Equal(5.0, min);
        Assert.Equal(25.0, max);
    }

    [Fact]
    public void GetMinMaxWithDualSelectorsNegativeValuesShouldHandleCorrectly()
    {
        var data = new List<TestPoint>
        {
            new TestPoint(-20.0, -5.0),
            new TestPoint(-25.0, -10.0),
            new TestPoint(-15.0, -8.0)
        };

        var (min, max) = DataHelper.GetMinMax(data, p => p.Low, p => p.High);

        Assert.Equal(-25.0, min);
        Assert.Equal(-5.0, max);
    }

    [Fact]
    public void GetMinMaxWithDualSelectorsMixedValuesShouldFindGlobalMinMax()
    {
        var data = new List<TestPoint>
        {
            new TestPoint(-10.0, 15.0),
            new TestPoint(5.0, 20.0),
            new TestPoint(-5.0, 10.0)
        };

        var (min, max) = DataHelper.GetMinMax(data, p => p.Low, p => p.High);

        Assert.Equal(-10.0, min);
        Assert.Equal(20.0, max);
    }

    [Fact]
    public void GetMinMaxWithSingleSelectorLargeDatasetShouldBeEfficient()
    {
        // Create a large dataset to verify performance
        var data = new List<PointD>();
        for (var i = 0; i < 10000; i++)
        {
            data.Add(new PointD(i, i * 2.0));
        }

        var (minX, maxX) = DataHelper.GetMinMax(data, p => p.X);

        Assert.Equal(0, minX);
        Assert.Equal(9999, maxX);
    }

    [Fact]
    public void GetMinMaxWithDualSelectorsOverlappingRangesShouldFindTrueMinMax()
    {
        // Test where some low values are higher than some high values
        var data = new List<TestPoint>
        {
            new TestPoint(20.0, 30.0), // Range: 20-30
            new TestPoint(10.0, 15.0), // Range: 10-15
            new TestPoint(25.0, 35.0)  // Range: 25-35
        };

        var (min, max) = DataHelper.GetMinMax(data, p => p.Low, p => p.High);

        Assert.Equal(10.0, min); // Minimum of all low values
        Assert.Equal(35.0, max); // Maximum of all high values
    }

    [Fact]
    public void GetMinMaxWithSingleSelectorInfinityValuesShouldIgnoreNonFinite()
    {
        var data = new List<PointD>
        {
            new PointD(double.NegativeInfinity, 10.0),
            new PointD(5.0, double.PositiveInfinity),
            new PointD(3.0, 15.0)
        };

        var (minX, maxX) = DataHelper.GetMinMax(data, p => p.X);
        var (minY, maxY) = DataHelper.GetMinMax(data, p => p.Y);

        Assert.Equal(3.0, minX);
        Assert.Equal(5.0, maxX);
        Assert.Equal(10.0, minY);
        Assert.Equal(15.0, maxY);
    }
}
