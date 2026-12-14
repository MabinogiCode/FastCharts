using FastCharts.Core.Interaction;
using Xunit;

namespace FastCharts.Core.Tests;

public class LegendHitTests
{
    [Fact]
    public void LegendHitShouldHaveDefaultValuesWhenCreated()
    {
        // Act
        var hit = new LegendHit();

        // Assert
        Assert.Equal(0, hit.X);
        Assert.Equal(0, hit.Y);
        Assert.Equal(0, hit.Width);
        Assert.Equal(0, hit.Height);
        Assert.Null(hit.SeriesReference);
    }

    [Fact]
    public void LegendHitShouldAllowSettingAllPropertiesWhenModified()
    {
        // Arrange
        var hit = new LegendHit();
        var seriesRef = new { Name = "Test" };

        // Act
        hit.X = 10.5;
        hit.Y = 20.7;
        hit.Width = 100.0;
        hit.Height = 50.0;
        hit.SeriesReference = seriesRef;

        // Assert
        Assert.Equal(10.5, hit.X);
        Assert.Equal(20.7, hit.Y);
        Assert.Equal(100.0, hit.Width);
        Assert.Equal(50.0, hit.Height);
        Assert.Same(seriesRef, hit.SeriesReference);
    }

    [Fact]
    public void SeriesReferenceShouldAcceptDifferentTypesWhenAssigned()
    {
        // Arrange
        var hit = new LegendHit();

        // Act & Assert - Should accept string
        hit.SeriesReference = "String reference";
        Assert.Equal("String reference", hit.SeriesReference);

        // Act & Assert - Should accept object
        var objRef = new { Id = 1, Name = "Test" };
        hit.SeriesReference = objRef;
        Assert.Same(objRef, hit.SeriesReference);

        // Act & Assert - Should accept null
        hit.SeriesReference = null;
        Assert.Null(hit.SeriesReference);
    }
}