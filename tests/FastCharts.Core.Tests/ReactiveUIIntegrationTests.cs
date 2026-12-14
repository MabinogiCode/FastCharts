using System;
using System.Collections.Generic;
using System.ComponentModel;
using FastCharts.Core;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Interaction;
using FastCharts.Core.Themes.BuiltIn;
using ReactiveUI;
using Xunit;

namespace FastCharts.Core.Tests;

/// <summary>
/// Tests validating ReactiveUI MVVM integration with ChartModel
/// </summary>
public class ReactiveUIIntegrationTests
{
    [Fact]
    public void ChartModelShouldImplementINotifyPropertyChangedAndWorkWithReactiveUI()
    {
        // Arrange
        var chartModel = new ChartModel();
        var observed = new List<ITheme>();

        // Act - ReactiveUI WhenAnyValue observes standard INotifyPropertyChanged without ReactiveObject inheritance
        using var sub = chartModel.WhenAnyValue(x => x.Theme).Subscribe(t => observed.Add(t));
        chartModel.Theme = new DarkTheme();

        // Assert
        Assert.IsAssignableFrom<INotifyPropertyChanged>(chartModel);
        Assert.Equal(2, observed.Count);
        Assert.IsType<DarkTheme>(observed[1]);
    }

    [Fact]
    public void ThemePropertyShouldTriggerPropertyChangedNotification()
    {
        // Arrange
        var chartModel = new ChartModel();
        var propertyChanged = false;
        var propertyName = string.Empty;

        chartModel.PropertyChanged += (sender, e) =>
        {
            propertyChanged = true;
            propertyName = e.PropertyName ?? string.Empty;
        };

        // Act
        chartModel.Theme = new DarkTheme();

        // Assert
        Assert.True(propertyChanged);
        Assert.Equal(nameof(ChartModel.Theme), propertyName);
    }

    [Fact]
    public void PlotMarginsPropertyShouldTriggerPropertyChangedNotification()
    {
        // Arrange
        var chartModel = new ChartModel();
        var propertyChanged = false;

        chartModel.PropertyChanged += (sender, e) => propertyChanged = true;

        // Act
        chartModel.PlotMargins = new Primitives.Margins(10, 20, 30, 40);

        // Assert
        Assert.True(propertyChanged);
    }

    [Fact]
    public void InteractionStatePropertyShouldTriggerPropertyChangedNotification()
    {
        // Arrange
        var chartModel = new ChartModel();
        var propertyChanged = false;

        chartModel.PropertyChanged += (sender, e) => propertyChanged = true;

        // Act
        chartModel.InteractionState = new InteractionState();

        // Assert
        Assert.True(propertyChanged);
    }

    [Fact]
    public void RaiseAndSetIfChangedShouldOnlyTriggerWhenValueChanges()
    {
        // Arrange
        var chartModel = new ChartModel();
        var changeCount = 0;

        chartModel.PropertyChanged += (sender, e) =>
        {
            if (e.PropertyName == nameof(ChartModel.Theme))
            {
                changeCount++;
            }
        };

        var theme = new DarkTheme();

        // Act - Set same theme twice
        chartModel.Theme = theme;
        chartModel.Theme = theme; // Should not trigger change

        // Assert
        Assert.Equal(1, changeCount); // Only first assignment should trigger
    }

    [Fact]
    public void InteractionStateShouldSupportPropertyChanged()
    {
        // Arrange
        var interactionState = new InteractionState();
        var propertyChanged = false;

        interactionState.PropertyChanged += (sender, e) => propertyChanged = true;

        // Act
        interactionState.ShowCrosshair = true;

        // Assert
        Assert.True(propertyChanged);
    }

    [Fact]
    public void InteractionStateDataCoordinatesShouldTriggerPropertyChanged()
    {
        // Arrange
        var interactionState = new InteractionState();
        var propertyChangedCount = 0;

        interactionState.PropertyChanged += (sender, e) => propertyChangedCount++;

        // Act
        interactionState.DataX = 10.5;
        interactionState.DataY = 20.7;

        // Assert
        Assert.True(propertyChangedCount > 0);
    }

    [Fact]
    public void LegendHitShouldStoreHitBoxProperties()
    {
        // Arrange & Act
        var legendHit = new LegendHit { X = 10.0, Y = 20.0, Width = 80.0, Height = 16.0 };

        // Assert
        Assert.Equal(10.0, legendHit.X);
        Assert.Equal(20.0, legendHit.Y);
        Assert.Equal(80.0, legendHit.Width);
        Assert.Equal(16.0, legendHit.Height);
    }

    [Fact]
    public void TooltipSeriesValueShouldStoreSeriesProperties()
    {
        // Arrange & Act
        var tooltipValue = new TooltipSeriesValue { Title = "Series 1", X = 1.5, Y = 2.5 };

        // Assert
        Assert.Equal("Series 1", tooltipValue.Title);
        Assert.Equal(1.5, tooltipValue.X);
        Assert.Equal(2.5, tooltipValue.Y);
    }

    [Fact]
    public void ChartModelShouldPreserveExistingFunctionality()
    {
        // Arrange
        var chartModel = new ChartModel();

        // Act & Assert - All existing functionality should still work
        Assert.NotNull(chartModel.Theme);
        Assert.NotNull(chartModel.Series);
        Assert.NotNull(chartModel.XAxis);
        Assert.NotNull(chartModel.YAxis);
        Assert.NotNull(chartModel.Legend);
        Assert.NotNull(chartModel.Behaviors);

        // Methods should still work
        Assert.Null(Record.Exception(() => chartModel.AutoFitDataRange()));
        Assert.Null(Record.Exception(() => chartModel.UpdateScales(800, 600)));
        Assert.Null(Record.Exception(() => chartModel.EnsureSecondaryYAxis()));
    }

    [Fact]
    public void ChartModelThemeChangesShouldBeBindable()
    {
        // Arrange
        var chartModel = new ChartModel();
        var initialTheme = chartModel.Theme;

        // Act
        chartModel.Theme = new DarkTheme();

        // Assert
        Assert.NotSame(initialTheme, chartModel.Theme);
        Assert.IsType<DarkTheme>(chartModel.Theme);
    }

    [Fact]
    public void InteractionStatePropertiesShouldBeIndependentlyBindable()
    {
        // Arrange
        var state = new InteractionState();
        var showCrosshairChanged = false;
        var dataXChanged = false;

        state.PropertyChanged += (sender, e) =>
        {
            if (e.PropertyName == nameof(InteractionState.ShowCrosshair))
            {
                showCrosshairChanged = true;
            }
            if (e.PropertyName == nameof(InteractionState.DataX))
            {
                dataXChanged = true;
            }
        };

        // Act
        state.ShowCrosshair = true;
        state.DataX = 42.0;

        // Assert
        Assert.True(showCrosshairChanged);
        Assert.True(dataXChanged);
    }
}