using FastCharts.Core.Utilities;

using FluentAssertions;

using Xunit;

namespace FastCharts.Core.Tests;

public class DoubleUtilsTests
{
    [Fact]
    public void AreEqualWithEqualValuesShouldReturnTrue()
    {
        var a = 1.0;
        var b = 1.0;

        DoubleUtils.AreEqual(a, b).Should().BeTrue();
    }

    [Fact]
    public void AreEqualWithVeryCloseValuesShouldReturnTrue()
    {
        var a = 0.1 + 0.2;
        var b = 0.3;

        DoubleUtils.AreEqual(a, b).Should().BeTrue();
    }

    [Fact]
    public void AreEqualWithDifferentValuesShouldReturnFalse()
    {
        var a = 1.0;
        var b = 2.0;

        DoubleUtils.AreEqual(a, b).Should().BeFalse();
    }

    [Fact]
    public void IsZeroWithZeroShouldReturnTrue()
    {
        var value = 0.0;

        DoubleUtils.IsZero(value).Should().BeTrue();
    }

    [Fact]
    public void IsZeroWithVerySmallValueShouldReturnTrue()
    {
        var value = 1e-16;

        DoubleUtils.IsZero(value).Should().BeTrue();
    }

    [Fact]
    public void IsZeroWithNonZeroValueShouldReturnFalse()
    {
        var value = 1.0;

        DoubleUtils.IsZero(value).Should().BeFalse();
    }

    [Fact]
    public void AreEqualWithNaNShouldHandleCorrectly()
    {
        var a = double.NaN;
        var b = double.NaN;

        DoubleUtils.AreEqual(a, b).Should().BeTrue();
        DoubleUtils.AreEqual(a, 1.0).Should().BeFalse();
    }

    [Fact]
    public void AreEqualWithInfinityShouldHandleCorrectly()
    {
        var a = double.PositiveInfinity;
        var b = double.PositiveInfinity;
        var c = double.NegativeInfinity;

        DoubleUtils.AreEqual(a, b).Should().BeTrue();
        DoubleUtils.AreEqual(a, c).Should().BeFalse();
    }

    [Fact]
    public void AreNotEqualShouldBeOppositeOfAreEqual()
    {
        var a = 1.0;
        var b = 1.0;
        var c = 2.0;

        DoubleUtils.AreNotEqual(a, b).Should().BeFalse();
        DoubleUtils.AreNotEqual(a, c).Should().BeTrue();
    }

    [Fact]
    public void IsNotZeroShouldBeOppositeOfIsZero()
    {
        var zero = 0.0;
        var nonZero = 1.0;

        DoubleUtils.IsNotZero(zero).Should().BeFalse();
        DoubleUtils.IsNotZero(nonZero).Should().BeTrue();
    }

    [Fact]
    public void AreEqualWithCustomEpsilonShouldRespectEpsilon()
    {
        var a = 1.0;
        var b = 1.1;
        var largeEpsilon = 0.2;
        var smallEpsilon = 0.05;

        DoubleUtils.AreEqual(a, b, largeEpsilon).Should().BeTrue();
        DoubleUtils.AreEqual(a, b, smallEpsilon).Should().BeFalse();
    }
}