using FastCharts.Core.Interaction;
using Xunit;

namespace FastCharts.Core.Tests;

/// <summary>
/// Tests validating the 1-class-per-file separation for Interaction classes
/// </summary>
public class InteractionClassesSeparationTests
{
    [Fact]
    public void InteractionStateShouldBeCreatable()
    {
        // Arrange & Act
        var interactionState = new InteractionState();

        // Assert
        Assert.NotNull(interactionState);
        Assert.False(interactionState.ShowCrosshair); // Default value
    }

    [Fact]
    public void LegendHitShouldBeCreatable()
    {
        // Arrange & Act
        var legendHit = new LegendHit();

        // Assert
        Assert.NotNull(legendHit);
        Assert.Equal(0.0, legendHit.X); // Default value
        Assert.Equal(0.0, legendHit.Y); // Default value
    }

    [Fact]
    public void TooltipSeriesValueShouldBeCreatable()
    {
        // Arrange & Act
        var tooltipValue = new TooltipSeriesValue();

        // Assert
        Assert.NotNull(tooltipValue);
        Assert.Null(tooltipValue.Title); // Default value
        Assert.Equal(0.0, tooltipValue.X); // Default value
        Assert.Equal(0.0, tooltipValue.Y); // Default value
    }

    [Fact]
    public void InteractionStateShouldReferenceOtherClasses()
    {
        // Arrange
        var interactionState = new InteractionState();

        // Act & Assert
        Assert.NotNull(interactionState.TooltipSeries);
        Assert.Empty(interactionState.TooltipSeries);

        Assert.NotNull(interactionState.LegendHits);
        Assert.Empty(interactionState.LegendHits);

        // Should be able to add instances
        interactionState.TooltipSeries.Add(new TooltipSeriesValue { Title = "Test" });
        interactionState.LegendHits.Add(new LegendHit { X = 10, Y = 20 });

        Assert.Single(interactionState.TooltipSeries);
        Assert.Single(interactionState.LegendHits);
    }

    [Fact]
    public void AllInteractionClassesShouldSupportLightweightContracts()
    {
        // Arrange
        var interactionState = new InteractionState();
        var legendHit = new LegendHit();
        var tooltipValue = new TooltipSeriesValue();

        // Assert - InteractionState implements INotifyPropertyChanged without ReactiveUI;
        // LegendHit and TooltipSeriesValue are lightweight per-frame DTOs
        Assert.IsAssignableFrom<System.ComponentModel.INotifyPropertyChanged>(interactionState);
        Assert.NotNull(legendHit);
        Assert.NotNull(tooltipValue);
    }
}