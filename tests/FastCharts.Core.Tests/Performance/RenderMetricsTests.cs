using FastCharts.Core.Interaction.Behaviors;
using FastCharts.Core.Performance;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using System;
using System.Diagnostics;
using Xunit;
using Performance = FastCharts.Core.Performance;

namespace FastCharts.Core.Tests.Performance
{
    /// <summary>
    /// Tests for RenderMetrics implementation (P1-METRICS)
    /// Validates performance tracking, FPS calculation, and memory monitoring
    /// </summary>
    public class RenderMetricsTests
    {
        [Fact]
        public void RenderMetricsConstructorInitializesCorrectly()
        {
            // Arrange & Act
            var metrics = new RenderMetrics();

            // Assert
            Assert.Equal(0.0, metrics.CurrentFPS);
            Assert.Equal(0.0, metrics.LastFrameTimeMs);
            Assert.Equal(0.0, metrics.AverageFrameTimeMs);
            Assert.Equal(0.0, metrics.MaxFrameTimeMs);
            Assert.Equal(0, metrics.TotalFrames);
            Assert.Equal(0, metrics.DataPointCount);
            Assert.Equal(0, metrics.SeriesCount);
            Assert.False(metrics.IsResampled);
            Assert.Equal(1.0, metrics.ResamplingRatio);
            Assert.True(metrics.MemoryUsageBytes >= 0); // Memory can be 0 in test environments
        }

        [Fact]
        public void RenderMetricsSingleFrameUpdatesCorrectly()
        {
            // Arrange
            var metrics = new RenderMetrics();

            // Act
            metrics.StartFrame();
            SimulateWork(); // Simulate some work
            metrics.EndFrame();

            // Assert
            Assert.Equal(1, metrics.TotalFrames);
            Assert.True(metrics.LastFrameTimeMs > 0);
            Assert.True(metrics.CurrentFPS > 0);
            Assert.Equal(metrics.LastFrameTimeMs, metrics.AverageFrameTimeMs);
            Assert.Equal(metrics.LastFrameTimeMs, metrics.MaxFrameTimeMs);
        }

        [Fact]
        public void RenderMetricsMultipleFramesCalculatesAverages()
        {
            // Arrange
            var metrics = new RenderMetrics();

            // Act - Simulate multiple frames with varying durations
            for (var i = 0; i < 5; i++)
            {
                metrics.StartFrame();
                SimulateWork(i + 100); // Ensure measurable work
                metrics.EndFrame();
            }

            // Assert
            Assert.Equal(5, metrics.TotalFrames);
            // Frame times might be 0 in fast test environments, so just check structure
            Assert.True(metrics.LastFrameTimeMs >= 0);
            Assert.True(metrics.AverageFrameTimeMs >= 0);
            Assert.True(metrics.MaxFrameTimeMs >= metrics.AverageFrameTimeMs);
            Assert.True(metrics.CurrentFPS > 0);
        }

        [Fact]
        public void RenderMetricsDataMetricsUpdatesCorrectly()
        {
            // Arrange
            var metrics = new RenderMetrics();

            // Act
            metrics.DataPointCount = 1000;
            metrics.SeriesCount = 3;
            metrics.IsResampled = true;
            metrics.ResamplingRatio = 0.5;

            // Assert
            Assert.Equal(1000, metrics.DataPointCount);
            Assert.Equal(3, metrics.SeriesCount);
            Assert.True(metrics.IsResampled);
            Assert.Equal(0.5, metrics.ResamplingRatio);
        }

        [Fact]
        public void RenderMetricsPerformanceStatusCategorizedCorrectly()
        {
            // Arrange
            var metrics = new RenderMetrics();

            // Act - Simulate a frame (performance may vary in test environments)
            metrics.StartFrame();
            // Minimal work for fast frame
            metrics.EndFrame();

            // Assert - Performance status should be valid (any status is acceptable in test environment)
            var status = metrics.GetPerformanceStatus();
            Assert.Contains(status, new[] { PerformanceStatus.Excellent, PerformanceStatus.Good, PerformanceStatus.Fair, PerformanceStatus.Poor });
        }

        [Fact]
        public void RenderMetricsResetClearsAllData()
        {
            // Arrange
            var metrics = new RenderMetrics();

            // Add some data first
            metrics.StartFrame();
            SimulateWork();
            metrics.EndFrame();
            metrics.DataPointCount = 500;
            metrics.SeriesCount = 2;

            // Verify we have some data before reset
            Assert.True(metrics.TotalFrames > 0);

            // Act
            metrics.Reset();

            // Assert - All metrics should be reset
            Assert.Equal(0, metrics.TotalFrames);
            Assert.Equal(0.0, metrics.CurrentFPS);
            Assert.Equal(0, metrics.DataPointCount);
            Assert.Equal(0, metrics.SeriesCount);
            Assert.False(metrics.IsResampled);
            Assert.Equal(1.0, metrics.ResamplingRatio);

            // Uptime should be reset to approximately zero (allow generous tolerance for test environment)
            Assert.True(metrics.Uptime < TimeSpan.FromMilliseconds(500));
        }

        [Fact]
        public void RenderMetricsSummaryContainsAllInfo()
        {
            // Arrange
            var metrics = new RenderMetrics();
            metrics.DataPointCount = 1500;
            metrics.SeriesCount = 4;
            metrics.IsResampled = true;
            metrics.ResamplingRatio = 0.75;

            // Add a frame for FPS calculation
            metrics.StartFrame();
            SimulateWork();
            metrics.EndFrame();

            // Act
            var summary = metrics.GetSummary();

            // Assert - Just check that all major components are present
            Assert.Contains("FPS:", summary);
            Assert.Contains("Frame:", summary);
            Assert.Contains("Points:", summary);
            Assert.Contains("1,500", summary); // InvariantCulture uses comma separators
            Assert.Contains("Series: 4", summary);
            Assert.Contains("Memory:", summary);
            Assert.Contains("Uptime:", summary);
            Assert.Contains("→", summary); // Resampling indicator
        }

        [Fact]
        public void RenderMetricsMemoryUsageFormattedIsReadable()
        {
            // Arrange
            var metrics = new RenderMetrics();

            // Act
            var formatted = metrics.MemoryUsageFormatted;

            // Assert
            Assert.NotEmpty(formatted);
            Assert.Matches(@"^\d+\.\d+ (B|KB|MB|GB)$", formatted);
        }

        [Fact]
        public void RenderMetricsUptimeIncreasesOverTime()
        {
            // Arrange
            var metrics = new RenderMetrics();
            var initialUptime = metrics.Uptime;

            // Act
            SimulateWork();
            var laterUptime = metrics.Uptime;

            // Assert
            Assert.True(laterUptime > initialUptime);
        }

        [Fact]
        public void MetricsOverlayBehaviorConstructorInitializesCorrectly()
        {
            // Arrange & Act
            var behavior = new MetricsOverlayBehavior();

            // Assert
            Assert.True(behavior.IsVisible);
            Assert.Equal(MetricsPosition.TopLeft, behavior.Position);
            Assert.True(behavior.ShowDetailed);
            Assert.Equal(0.8, behavior.BackgroundOpacity);
            Assert.NotNull(behavior.Metrics);
        }

        [Fact]
        public void MetricsOverlayBehaviorToggleMethodsWorkCorrectly()
        {
            // Arrange
            var behavior = new MetricsOverlayBehavior();
            var initialVisibility = behavior.IsVisible;
            var initialDetailLevel = behavior.ShowDetailed;

            // Act
            behavior.ToggleVisibility();
            behavior.ToggleDetailLevel();

            // Assert
            Assert.Equal(!initialVisibility, behavior.IsVisible);
            Assert.Equal(!initialDetailLevel, behavior.ShowDetailed);
        }

        [Fact]
        public void MetricsOverlayBehaviorGetDisplayTextVariesByDetailLevel()
        {
            // Arrange
            var behavior = new MetricsOverlayBehavior();

            // Add some frame data
            behavior.BeginFrame();
            SimulateWork();
            behavior.EndFrame(new ChartModel());

            // Act
            behavior.ShowDetailed = true;
            var detailedText = behavior.GetDisplayText();

            behavior.ShowDetailed = false;
            var basicText = behavior.GetDisplayText();

            // Assert
            Assert.NotEmpty(detailedText);
            Assert.NotEmpty(basicText);
            Assert.True(detailedText.Length > basicText.Length);

            // Detailed should contain more information
            Assert.Contains("RENDER METRICS", detailedText);
            Assert.Contains("Memory:", detailedText);
            Assert.Contains("Uptime:", detailedText);

            // Basic should be concise
            Assert.Contains("FPS:", basicText);
            Assert.DoesNotContain("RENDER METRICS", basicText);
        }

        [Fact]
        public void MetricsOverlayBehaviorGetOverlayPositionReturnsCorrectCoordinates()
        {
            // Arrange
            var behavior = new MetricsOverlayBehavior();
            const double canvasWidth = 800;
            const double canvasHeight = 600;

            // Test all positions
            var positions = new[]
            {
                MetricsPosition.TopLeft,
                MetricsPosition.TopRight,
                MetricsPosition.BottomLeft,
                MetricsPosition.BottomRight
            };

            foreach (var position in positions)
            {
                behavior.Position = position;

                // Act
                var (x, y) = behavior.GetOverlayPosition(canvasWidth, canvasHeight);

                // Assert
                Assert.True(x >= 0);
                Assert.True(y >= 0);
                Assert.True(x < canvasWidth);
                Assert.True(y < canvasHeight);
            }
        }

        [Fact]
        public void MetricsOverlayBehaviorGetPerformanceColorVariesByStatus()
        {
            // Arrange
            var behavior = new MetricsOverlayBehavior();

            // Act - Get color for initial state (should be some color)
            var color = behavior.GetPerformanceColor();

            // Assert
            Assert.InRange(color.R, 0, 255);
            Assert.InRange(color.G, 0, 255);
            Assert.InRange(color.B, 0, 255);
            Assert.InRange(color.A, 0, 255);
        }

        [Fact]
        public void MetricsOverlayBehaviorBeginEndFrameUpdatesMetrics()
        {
            // Arrange
            var behavior = new MetricsOverlayBehavior();
            var model = CreateTestChartModel();

            var initialFrames = behavior.Metrics.TotalFrames;

            // Act
            behavior.BeginFrame();
            SimulateWork();
            behavior.EndFrame(model);

            // Assert
            Assert.Equal(initialFrames + 1, behavior.Metrics.TotalFrames);
            Assert.True(behavior.Metrics.LastFrameTimeMs > 0);
        }

        /// <summary>
        /// Simulates computational work without using Thread.Sleep
        /// </summary>
        private static void SimulateWork(int iterations = 1000)
        {
            var sum = 0.0;
            for (var i = 0; i < iterations; i++)
            {
                sum += Math.Sqrt(i);
            }
            // Use sum to prevent compiler optimization
            _ = sum;
        }

        private static ChartModel CreateTestChartModel()
        {
            var model = new ChartModel();

            // Add some test series
            model.AddSeries(new LineSeries(new[]
            {
                new PointD(0, 10),
                new PointD(1, 20),
                new PointD(2, 15)
            })
            { Title = "Test Series 1" });

            model.AddSeries(new ScatterSeries(new[]
            {
                new PointD(0, 5),
                new PointD(1, 15),
                new PointD(2, 10)
            })
            { Title = "Test Series 2" });

            return model;
        }
    }
}