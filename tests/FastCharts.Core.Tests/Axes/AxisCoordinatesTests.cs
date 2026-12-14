using FastCharts.Core.Axes;
using FastCharts.Core.Primitives;


using Xunit;

namespace FastCharts.Core.Tests.Axes;

public class AxisCoordinatesTests
{
    [Fact]
    public void ToNormalizedOnLinearAxisIsProportional()
    {
        // Arrange
        var axis = new NumericAxis { VisibleRange = new FRange(0, 200) };

        // Act
        var t = AxisCoordinates.ToNormalized(axis, 50);

        // Assert
        Assert.InRange(t, (0.25) - (1e-12), (0.25) + (1e-12));
    }

    [Fact]
    public void ToNormalizedOnLogAxisIsLogarithmic()
    {
        // Arrange
        var axis = new LogarithmicAxis();
        axis.SetVisibleRange(1, 100);

        // Act
        var t = AxisCoordinates.ToNormalized(axis, 10);

        // Assert
        Assert.InRange(t, (0.5) - (1e-12), (0.5) + (1e-12));
    }

    [Fact]
    public void FromNormalizedOnLogAxisIsInverseOfToNormalized()
    {
        // Arrange
        var axis = new LogarithmicAxis();
        axis.SetVisibleRange(1, 1000);

        // Act
        var value = AxisCoordinates.FromNormalized(axis, AxisCoordinates.ToNormalized(axis, 42));

        // Assert
        Assert.InRange(value, (42) - (1e-9), (42) + (1e-9));
    }

    [Fact]
    public void ToNormalizedOnLogAxisClampsNonPositiveValues()
    {
        // Arrange
        var axis = new LogarithmicAxis();
        axis.SetVisibleRange(1, 100);

        // Act
        var t = AxisCoordinates.ToNormalized(axis, -5);

        // Assert
        Assert.False(double.IsNaN(t));
        Assert.False(double.IsInfinity(t));
        Assert.True(t < 0);
    }

    [Fact]
    public void ToNormalizedWithZeroSpanReturnsZero()
    {
        // Arrange
        var axis = new NumericAxis { VisibleRange = new FRange(5, 5) };

        // Act
        var t = AxisCoordinates.ToNormalized(axis, 7);

        // Assert
        Assert.Equal(0, t);
    }

    [Fact]
    public void FollowRelativeAppliesSameRelativeZoomToFollower()
    {
        // Arrange
        var leader = new NumericAxis();
        var follower = new NumericAxis { VisibleRange = new FRange(100, 200) };

        // Act: leader zooms on the upper half of [0, 10]
        AxisCoordinates.FollowRelative(leader, new FRange(0, 10), new FRange(5, 10), follower);

        // Assert
        Assert.InRange(follower.VisibleRange.Min, (150) - (1e-9), (150) + (1e-9));
        Assert.InRange(follower.VisibleRange.Max, (200) - (1e-9), (200) + (1e-9));
    }

    [Fact]
    public void FollowRelativeAppliesSameRelativePanToFollower()
    {
        // Arrange
        var leader = new NumericAxis();
        var follower = new NumericAxis { VisibleRange = new FRange(100, 200) };

        // Act: leader pans by 10% of its span
        AxisCoordinates.FollowRelative(leader, new FRange(0, 10), new FRange(1, 11), follower);

        // Assert
        Assert.InRange(follower.VisibleRange.Min, (110) - (1e-9), (110) + (1e-9));
        Assert.InRange(follower.VisibleRange.Max, (210) - (1e-9), (210) + (1e-9));
    }

    [Fact]
    public void FollowRelativeIgnoresInvalidLeaderRange()
    {
        // Arrange
        var leader = new NumericAxis();
        var follower = new NumericAxis { VisibleRange = new FRange(100, 200) };

        // Act
        AxisCoordinates.FollowRelative(leader, new FRange(3, 3), new FRange(0, 10), follower);

        // Assert
        Assert.Equal(new FRange(100, 200), follower.VisibleRange);
    }
}
