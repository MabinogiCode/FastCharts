using FastCharts.Core.Utilities;


using Xunit;

namespace FastCharts.Core.Tests;

public class DoubleUtilsTests
{
    [Fact]
    public void AreEqualWithEqualValuesShouldReturnTrue()
    {
        var a = 1.0;
        var b = 1.0;

        Assert.True(DoubleUtils.AreEqual(a, b));
    }

    [Fact]
    public void AreEqualWithVeryCloseValuesShouldReturnTrue()
    {
        var a = 0.1 + 0.2;
        var b = 0.3;

        Assert.True(DoubleUtils.AreEqual(a, b));
    }

    [Fact]
    public void AreEqualWithDifferentValuesShouldReturnFalse()
    {
        var a = 1.0;
        var b = 2.0;

        Assert.False(DoubleUtils.AreEqual(a, b));
    }

    [Fact]
    public void IsZeroWithZeroShouldReturnTrue()
    {
        var value = 0.0;

        Assert.True(DoubleUtils.IsZero(value));
    }

    [Fact]
    public void IsZeroWithVerySmallValueShouldReturnTrue()
    {
        var value = 1e-16;

        Assert.True(DoubleUtils.IsZero(value));
    }

    [Fact]
    public void IsZeroWithNonZeroValueShouldReturnFalse()
    {
        var value = 1.0;

        Assert.False(DoubleUtils.IsZero(value));
    }

    [Fact]
    public void AreEqualWithNaNShouldHandleCorrectly()
    {
        var a = double.NaN;
        var b = double.NaN;

        Assert.True(DoubleUtils.AreEqual(a, b));
        Assert.False(DoubleUtils.AreEqual(a, 1.0));
    }

    [Fact]
    public void AreEqualWithInfinityShouldHandleCorrectly()
    {
        var a = double.PositiveInfinity;
        var b = double.PositiveInfinity;
        var c = double.NegativeInfinity;

        Assert.True(DoubleUtils.AreEqual(a, b));
        Assert.False(DoubleUtils.AreEqual(a, c));
    }

    [Fact]
    public void AreNotEqualShouldBeOppositeOfAreEqual()
    {
        var a = 1.0;
        var b = 1.0;
        var c = 2.0;

        Assert.False(DoubleUtils.AreNotEqual(a, b));
        Assert.True(DoubleUtils.AreNotEqual(a, c));
    }

    [Fact]
    public void IsNotZeroShouldBeOppositeOfIsZero()
    {
        var zero = 0.0;
        var nonZero = 1.0;

        Assert.False(DoubleUtils.IsNotZero(zero));
        Assert.True(DoubleUtils.IsNotZero(nonZero));
    }

    [Fact]
    public void AreEqualWithCustomEpsilonShouldRespectEpsilon()
    {
        var a = 1.0;
        var b = 1.1;
        var largeEpsilon = 0.2;
        var smallEpsilon = 0.05;

        Assert.True(DoubleUtils.AreEqual(a, b, largeEpsilon));
        Assert.False(DoubleUtils.AreEqual(a, b, smallEpsilon));
    }
}