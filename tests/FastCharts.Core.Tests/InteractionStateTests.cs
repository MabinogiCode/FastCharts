using FastCharts.Core.Interaction;
using Xunit;

namespace FastCharts.Core.Tests;

public class InteractionStateTests
{
    [Fact]
    public void InteractionStateShouldHaveDefaultValuesWhenCreated()
    {
        // Act
        var state = new InteractionState();

        // Assert
        Assert.False(state.ShowCrosshair);
        Assert.Equal(0, state.PixelX);
        Assert.Equal(0, state.PixelY);
        Assert.Null(state.DataX);
        Assert.Null(state.DataY);
        Assert.Null(state.TooltipText);
        Assert.NotNull(state.TooltipSeries);
        Assert.Empty(state.TooltipSeries);
        Assert.False(state.TooltipLocked);
        Assert.Null(state.TooltipAnchorX);
        Assert.False(state.ShowSelectionRect);
        Assert.Equal(0, state.SelX1);
        Assert.Equal(0, state.SelY1);
        Assert.Equal(0, state.SelX2);
        Assert.Equal(0, state.SelY2);
        Assert.False(state.ShowNearest);
        Assert.Equal(0, state.NearestDataX);
        Assert.Equal(0, state.NearestDataY);
        Assert.NotNull(state.LegendHits);
        Assert.Empty(state.LegendHits);
        Assert.False(state.IsPanning);
    }

    [Fact]
    public void InteractionStateShouldAllowSettingAllPropertiesWhenModified()
    {
        // Arrange
        var state = new InteractionState();

        // Act
        state.ShowCrosshair = true;
        state.PixelX = 123.45;
        state.PixelY = 678.90;
        state.DataX = 10.5;
        state.DataY = 20.7;
        state.TooltipText = "Test tooltip";
        state.TooltipLocked = true;
        state.TooltipAnchorX = 15.3;
        state.ShowSelectionRect = true;
        state.SelX1 = 100;
        state.SelY1 = 200;
        state.SelX2 = 150;
        state.SelY2 = 250;
        state.ShowNearest = true;
        state.NearestDataX = 42.1;
        state.NearestDataY = 84.2;
        state.IsPanning = true;

        // Assert
        Assert.True(state.ShowCrosshair);
        Assert.Equal(123.45, state.PixelX);
        Assert.Equal(678.90, state.PixelY);
        Assert.Equal(10.5, state.DataX);
        Assert.Equal(20.7, state.DataY);
        Assert.Equal("Test tooltip", state.TooltipText);
        Assert.True(state.TooltipLocked);
        Assert.Equal(15.3, state.TooltipAnchorX);
        Assert.True(state.ShowSelectionRect);
        Assert.Equal(100, state.SelX1);
        Assert.Equal(200, state.SelY1);
        Assert.Equal(150, state.SelX2);
        Assert.Equal(250, state.SelY2);
        Assert.True(state.ShowNearest);
        Assert.Equal(42.1, state.NearestDataX);
        Assert.Equal(84.2, state.NearestDataY);
        Assert.True(state.IsPanning);
    }

    [Fact]
    public void TooltipSeriesShouldAllowAddingItemsWhenItemAdded()
    {
        // Arrange
        var state = new InteractionState();
        var tooltipValue = new TooltipSeriesValue
        {
            Title = "Series 1",
            X = 10.0,
            Y = 20.0,
            PaletteIndex = 0
        };

        // Act
        state.TooltipSeries.Add(tooltipValue);

        // Assert
        Assert.Single(state.TooltipSeries);
        Assert.Same(tooltipValue, state.TooltipSeries[0]);
    }

    [Fact]
    public void LegendHitsShouldAllowAddingItemsWhenItemAdded()
    {
        // Arrange
        var state = new InteractionState();
        var legendHit = new LegendHit
        {
            X = 10.0,
            Y = 20.0,
            Width = 100.0,
            Height = 50.0,
            SeriesReference = "Test Series"
        };

        // Act
        state.LegendHits.Add(legendHit);

        // Assert
        Assert.Single(state.LegendHits);
        Assert.Same(legendHit, state.LegendHits[0]);
    }

    [Fact]
    public void DataCoordinatesShouldAllowNullValuesWhenSetToNull()
    {
        // Arrange
        var state = new InteractionState
        {
            DataX = 10.5,
            DataY = 20.7
        };

        // Act
        state.DataX = null;
        state.DataY = null;

        // Assert
        Assert.Null(state.DataX);
        Assert.Null(state.DataY);
    }

    [Fact]
    public void TooltipAnchorXShouldAllowNullValueWhenSetToNull()
    {
        // Arrange
        var state = new InteractionState
        {
            TooltipAnchorX = 123.45
        };

        // Act
        state.TooltipAnchorX = null;

        // Assert
        Assert.Null(state.TooltipAnchorX);
    }
}