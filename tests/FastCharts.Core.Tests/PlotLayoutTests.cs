using FastCharts.Core.Axes;
using FastCharts.Core.Formatting;
using FastCharts.Core.Helpers;
using FastCharts.Core.Interaction;
using FastCharts.Core.Interaction.Behaviors;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;


using Xunit;

namespace FastCharts.Core.Tests;

/// <summary>
/// Renderer and interactions share <see cref="PlotLayout"/>: with a secondary Y axis the right
/// margin is widened for its labels, and hit-testing must use the same plot rectangle.
/// </summary>
public class PlotLayoutTests
{
    [Fact]
    public void ComputeWithoutSecondaryAxisUsesPlotMargins()
    {
        var area = PlotLayout.Compute(new Margins(48, 16, 16, 36), false, 500, 300);

        Assert.Equal(48, area.Left);
        Assert.Equal(16, area.Top);
        Assert.Equal(500 - 48 - 16, area.Width);
        Assert.Equal(300 - 16 - 36, area.Height);
    }

    [Fact]
    public void ComputeWithSecondaryAxisWidensRightMargin()
    {
        var area = PlotLayout.Compute(new Margins(48, 16, 16, 36), true, 500, 300);

        Assert.Equal(500 - 48 - PlotLayout.SecondaryAxisMinRightMargin, area.Width);
    }

    [Fact]
    public void ComputeClampsToEmptyArea()
    {
        var area = PlotLayout.Compute(new Margins(48, 16, 16, 36), false, 20, 20);

        Assert.True(area.IsEmpty);
        Assert.Equal(0, area.Width);
    }

    [Fact]
    public void NearestPointMatchesRenderedPositionWithSecondaryAxis()
    {
        // Arrange: point at the right end of the X range, chart with a secondary axis
        using var model = new ChartModel();
        model.AddSeries(new LineSeries(new[] { new PointD(0, 0), new PointD(10, 10) }));
        model.AddSeries(new LineSeries(new[] { new PointD(0, 100), new PointD(10, 200) }) { YAxisIndex = 1 });
        var area = PlotLayout.Compute(model, 464, 152);

        // Act: cursor exactly where the renderer draws (10, 10): the plot's top-right corner
        var ev = new InteractionEvent(PointerEventType.Move, PointerButton.None, new PointerModifiers(), area.Right, area.Top, 0, 464, 152);
        new NearestPointBehavior { MaxPixelDistance = 2 }.OnEvent(model, ev);

        // Assert
        Assert.True(model.InteractionState!.ShowNearest);
        Assert.Equal(10, model.InteractionState.NearestDataX);
    }

    [Fact]
    public void ComputeAutomaticallyWidensLeftAndRightMarginsForLongYLabels()
    {
        using var shortModel = new ChartModel();
        shortModel.YAxis.VisibleRange = new FRange(0, 100);
        var shortArea = PlotLayout.Compute(shortModel, 600, 400);

        using var longModel = new ChartModel();
        ((NumericAxis)longModel.YAxis).NumberFormatter = new ScientificNumberFormatter(4);
        longModel.YAxis.VisibleRange = new FRange(-1.25e8, -1.20e8);
        var longArea = PlotLayout.Compute(longModel, 600, 400);

        Assert.Equal(shortModel.PlotMargins.Left, shortArea.Left);
        Assert.True(longArea.Left > shortArea.Left, $"Expected widened left margin for long Y labels, got {longArea.Left} vs {shortArea.Left}");

        longModel.AddSeries(new LineSeries(new[] { new PointD(0, -1.25e8), new PointD(1, -1.20e8) }) { YAxisIndex = 1 });
        var secondary = (NumericAxis)longModel.YAxisSecondary!;
        secondary.NumberFormatter = new ScientificNumberFormatter(4);
        secondary.VisibleRange = new FRange(-1.25e8, -1.20e8);
        var withSecondaryArea = PlotLayout.Compute(longModel, 600, 400);

        Assert.True(
            PlotLayout.SecondaryAxisLabelWidth(longModel, 600) > PlotLayout.SecondaryAxisMinRightMargin,
            "Expected secondary Y axis margin to widen for long labels");
        Assert.True(withSecondaryArea.Right < longArea.Right);
    }
}
