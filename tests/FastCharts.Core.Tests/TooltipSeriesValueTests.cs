using FastCharts.Core.Interaction;
using Xunit;

namespace FastCharts.Core.Tests;

public class TooltipSeriesValueTests
{
    [Fact]
    public void TooltipSeriesValueShouldHaveDefaultValuesWhenCreated()
    {
        // Act
        var value = new TooltipSeriesValue();

        // Assert
        Assert.Null(value.Title);
        Assert.Equal(0, value.X);
        Assert.Equal(0, value.Y);
        Assert.Null(value.PaletteIndex);
    }

    [Fact]
    public void TooltipSeriesValueShouldAllowSettingAllPropertiesWhenModified()
    {
        // Arrange
        var value = new TooltipSeriesValue();

        // Act
        value.Title = "Test Series";
        value.X = 123.45;
        value.Y = 678.90;
        value.PaletteIndex = 2;

        // Assert
        Assert.Equal("Test Series", value.Title);
        Assert.Equal(123.45, value.X);
        Assert.Equal(678.90, value.Y);
        Assert.Equal(2, value.PaletteIndex);
    }

    [Fact]
    public void PaletteIndexShouldAllowNullWhenSetToNull()
    {
        // Arrange
        var value = new TooltipSeriesValue
        {
            PaletteIndex = 5
        };

        // Act
        value.PaletteIndex = null;

        // Assert
        Assert.Null(value.PaletteIndex);
    }
}