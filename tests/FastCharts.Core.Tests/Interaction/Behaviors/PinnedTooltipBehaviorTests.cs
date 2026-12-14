using FastCharts.Core.Interaction;
using FastCharts.Core.Interaction.Behaviors;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using System;
using System.Linq;
using Xunit;

namespace FastCharts.Core.Tests.Interaction.Behaviors
{
    /// <summary>
    /// Tests for PinnedTooltipBehavior implementation (P1-TOOLTIP-PIN)
    /// Validates pinning, unpinning, and multi-tooltip management
    /// </summary>
    public class PinnedTooltipBehaviorTests
    {
        private static (ChartModel model, InteractionState state) CreateTestModel()
        {
            var model = new ChartModel();

            // Add test data
            model.AddSeries(new LineSeries(new[]
            {
                new PointD(0, 10),
                new PointD(1, 20),
                new PointD(2, 15),
                new PointD(3, 25)
            })
            { Title = "Test Series" });

            model.AutoFitDataRange();
            model.UpdateScales(400, 300);

            var state = new InteractionState();
            model.InteractionState = state;

            return (model, state);
        }

        [Fact]
        public void PinnedTooltipBehaviorConstructorInitializesCorrectly()
        {
            // Arrange & Act
            var behavior = new PinnedTooltipBehavior();

            // Assert
            Assert.Equal(10, behavior.MaxPinnedTooltips);
            Assert.True(behavior.AutoRemoveOldest);
            Assert.Equal(15.0, behavior.ClickDetectionRadius);
            Assert.True(behavior.AutoRepositionOnTransform);
        }

        [Fact]
        public void InteractionStatePinCurrentTooltipCreatesNewPinnedTooltip()
        {
            // Arrange
            var (_, state) = CreateTestModel();

            // Setup current tooltip state
            state.DataX = 1.0;
            state.DataY = 20.0;
            state.PixelX = 100;
            state.PixelY = 150;
            state.TooltipText = "Test Series: 20.0";
            state.TooltipSeries.Add(new TooltipSeriesValue { Title = "Test Series", X = 1.0, Y = 20.0 });

            PinnedTooltip? createdTooltip = null;
            state.PinnedTooltipChanged += (s, e) =>
            {
                if (e.Action == PinnedTooltipAction.Pinned)
                {
                    createdTooltip = e.Tooltip;
                }
            };

            // Act
            var pinnedTooltip = state.PinCurrentTooltip("Test Pin");

            // Assert
            Assert.NotNull(pinnedTooltip);
            Assert.Equal(1.0, pinnedTooltip!.DataPosition.X);
            Assert.Equal(20.0, pinnedTooltip.DataPosition.Y);
            Assert.Equal("Test Series: 20.0", pinnedTooltip.Text);
            Assert.Equal("Test Pin", pinnedTooltip.Label);
            Assert.Single(pinnedTooltip.SeriesValues);
            Assert.True(pinnedTooltip.IsVisible);

            Assert.Single(state.PinnedTooltips);
            Assert.Equal(pinnedTooltip, state.PinnedTooltips[0]);

            Assert.Equal(pinnedTooltip, createdTooltip);
        }

        [Fact]
        public void InteractionStatePinCurrentTooltipNoTooltipAvailableReturnsNull()
        {
            // Arrange
            var (_, state) = CreateTestModel();

            // Don't set up any tooltip data

            // Act
            var pinnedTooltip = state.PinCurrentTooltip();

            // Assert
            Assert.Null(pinnedTooltip);
            Assert.Empty(state.PinnedTooltips);
        }

        [Fact]
        public void InteractionStateUnpinTooltipExistingTooltipRemovesTooltip()
        {
            // Arrange
            var (_, state) = CreateTestModel();
            state.DataX = 1.0;
            state.DataY = 20.0;
            state.TooltipText = "Test";
            state.TooltipSeries.Add(new TooltipSeriesValue { Title = "Test", X = 1.0, Y = 20.0 });

            var pinned = state.PinCurrentTooltip();
            Assert.NotNull(pinned);

            PinnedTooltipAction? lastAction = null;
            state.PinnedTooltipChanged += (s, e) => lastAction = e.Action;

            // Act
            var result = state.UnpinTooltip(pinned!.Id);

            // Assert
            Assert.True(result);
            Assert.Empty(state.PinnedTooltips);
            Assert.Equal(PinnedTooltipAction.Unpinned, lastAction);
        }

        [Fact]
        public void InteractionStateUnpinTooltipNonExistentTooltipReturnsFalse()
        {
            // Arrange
            var (_, state) = CreateTestModel();
            var randomId = Guid.NewGuid();

            // Act
            var result = state.UnpinTooltip(randomId);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public void InteractionStateToggleTooltipVisibilityExistingTooltipTogglesCorrectly()
        {
            // Arrange
            var (_, state) = CreateTestModel();
            state.DataX = 1.0;
            state.DataY = 20.0;
            state.TooltipText = "Test";
            state.TooltipSeries.Add(new TooltipSeriesValue());

            var pinned = state.PinCurrentTooltip();
            Assert.True(pinned!.IsVisible); // Initial state

            // Act - Toggle to invisible
            var result1 = state.ToggleTooltipVisibility(pinned.Id);

            // Assert
            Assert.Equal(false, result1);
            Assert.False(pinned.IsVisible);

            // Act - Toggle back to visible
            var result2 = state.ToggleTooltipVisibility(pinned.Id);

            // Assert
            Assert.Equal(true, result2);
            Assert.True(pinned.IsVisible);
        }

        [Fact]
        public void InteractionStateClearAllPinnedTooltipsRemovesAllTooltips()
        {
            // Arrange
            var (_, state) = CreateTestModel();

            // Add multiple pinned tooltips
            for (var i = 0; i < 3; i++)
            {
                state.DataX = i;
                state.DataY = i * 10;
                state.TooltipText = $"Test {i}";
                state.TooltipSeries.Clear();
                state.TooltipSeries.Add(new TooltipSeriesValue());
                state.PinCurrentTooltip($"Pin {i}");
            }

            Assert.Equal(3, state.PinnedTooltips.Count);

            PinnedTooltipAction? lastAction = null;
            state.PinnedTooltipChanged += (s, e) => lastAction = e.Action;

            // Act
            state.ClearAllPinnedTooltips();

            // Assert
            Assert.Empty(state.PinnedTooltips);
            Assert.Equal(PinnedTooltipAction.AllCleared, lastAction);
        }

        [Fact]
        public void InteractionStateGetVisiblePinnedTooltipsFiltersCorrectly()
        {
            // Arrange
            var (_, state) = CreateTestModel();

            // Add multiple tooltips with different visibility
            for (var i = 0; i < 4; i++)
            {
                state.DataX = i;
                state.DataY = i * 10;
                state.TooltipText = $"Test {i}";
                state.TooltipSeries.Clear();
                state.TooltipSeries.Add(new TooltipSeriesValue());
                var pinned = state.PinCurrentTooltip($"Pin {i}");

                // Make every other tooltip invisible
                if (i % 2 == 1)
                {
                    pinned!.IsVisible = false;
                }
            }

            // Act
            var visibleTooltips = state.GetVisiblePinnedTooltips().ToList();

            // Assert
            Assert.Equal(2, visibleTooltips.Count); // Tooltips 0 and 2 should be visible
            Assert.True(visibleTooltips.All(t => t.IsVisible));
        }

        [Fact]
        public void InteractionStateFindNearestPinnedTooltipFindsCorrectTooltip()
        {
            // Arrange
            var (_, state) = CreateTestModel();

            // Create tooltips at different positions
            var tooltips = new[]
            {
                (x: 100.0, y: 100.0, label: "Tooltip 1"),
                (x: 200.0, y: 150.0, label: "Tooltip 2"),
                (x: 300.0, y: 200.0, label: "Tooltip 3")
            };

            foreach (var (x, y, label) in tooltips)
            {
                state.DataX = x / 100.0; // Some data coordinate
                state.DataY = y / 100.0;
                state.PixelX = x;
                state.PixelY = y;
                state.TooltipText = label;
                state.TooltipSeries.Clear();
                state.TooltipSeries.Add(new TooltipSeriesValue());
                var pinned = state.PinCurrentTooltip(label);
                pinned!.PixelPosition = new PointD(x, y); // Manually set pixel position
            }

            // Act - Search near tooltip 2
            var nearest = state.FindNearestPinnedTooltip(205, 155, maxDistance: 20);

            // Assert
            Assert.NotNull(nearest);
            Assert.Equal("Tooltip 2", nearest!.Label);

            // Act - Search in empty area
            var notFound = state.FindNearestPinnedTooltip(50, 50, maxDistance: 20);

            // Assert
            Assert.Null(notFound);
        }

        [Fact]
        public void PinnedTooltipBehaviorRightClickPinsCurrentTooltip()
        {
            // Arrange
            var (model, state) = CreateTestModel();
            var behavior = new PinnedTooltipBehavior();

            // Setup current tooltip
            state.DataX = 1.5;
            state.DataY = 17.5;
            state.TooltipText = "Series: 17.5";
            state.TooltipSeries.Add(new TooltipSeriesValue { Title = "Series", X = 1.5, Y = 17.5 });

            var rightClickEvent = new InteractionEvent(
                PointerEventType.Down,
                PointerButton.Right,
                new PointerModifiers { Ctrl = false, Shift = false, Alt = false },
                150, 175, 0, 400, 300);

            // Act
            var handled = behavior.OnEvent(model, rightClickEvent);

            // Assert
            Assert.True(handled);
            Assert.Single(state.PinnedTooltips);
            Assert.Equal(1.5, state.PinnedTooltips[0].DataPosition.X);
            Assert.Equal(17.5, state.PinnedTooltips[0].DataPosition.Y);
        }

        [Fact]
        public void PinnedTooltipBehaviorMaxPinnedTooltipsEnforcesLimit()
        {
            // Arrange
            var (model, state) = CreateTestModel();
            var behavior = new PinnedTooltipBehavior { MaxPinnedTooltips = 2, AutoRemoveOldest = true };

            // Act - Pin 3 tooltips (exceeds limit of 2)
            for (var i = 0; i < 3; i++)
            {
                state.DataX = i;
                state.DataY = i * 10;
                state.TooltipText = $"Test {i}";
                state.TooltipSeries.Clear();
                state.TooltipSeries.Add(new TooltipSeriesValue());

                var rightClickEvent = new InteractionEvent(
                    PointerEventType.Down,
                    PointerButton.Right,
                    new PointerModifiers { Ctrl = false, Shift = false, Alt = false },
                    100 + i * 50, 100, 0, 400, 300);

                behavior.OnEvent(model, rightClickEvent);
            }

            // Assert - Should have only 2 tooltips (limit), with oldest removed
            Assert.Equal(2, state.PinnedTooltips.Count);

            // Verify all remaining tooltips have the "Pin " prefix (showing they were created by the behavior)
            var allLabels = state.PinnedTooltips.Select(t => t.Label).ToList();
            Assert.All(allLabels, label => Assert.StartsWith("Pin ", label));

            // Verify that the most recent tooltips are kept (should be the ones with highest data coordinates)
            var dataXValues = state.PinnedTooltips.Select(t => t.DataPosition.X).OrderBy(x => x).ToList();
            Assert.Equal(new[] { 1.0, 2.0 }, dataXValues); // Should keep tooltips from i=1 and i=2
        }

        [Fact]
        public void PinnedTooltipBehaviorGetUsageInstructionsReturnsHelpText()
        {
            // Act
            var instructions = PinnedTooltipBehavior.UsageInstructions;

            // Assert
            Assert.NotEmpty(instructions);
            Assert.Contains("Right-click", instructions);
            Assert.Contains("pin", instructions);
            Assert.Contains("remove", instructions);
        }
    }
}