using FastCharts.Core.Abstractions;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace FastCharts.Core.Tests.Series
{
    /// <summary>
    /// Tests for StreamingLineSeries implementation (P1-STREAM-APPEND)
    /// Validates streaming operations, rolling windows, and performance
    /// </summary>
    public class StreamingLineSeriesTests
    {
        [Fact]
        public void StreamingLineSeriesConstructorInitializesCorrectly()
        {
            // Arrange & Act
            var series = new StreamingLineSeries(maxPointCount: 1000, rollingWindow: TimeSpan.FromMinutes(30));

            // Assert
            Assert.Equal(1000, series.MaxPointCount);
            Assert.Equal(TimeSpan.FromMinutes(30), series.RollingWindowDuration);
            Assert.Equal(0, series.PointCount);
            Assert.True(series.IsEmpty);
            Assert.True(series.EnableAutoResampling);
        }

        [Fact]
        public void StreamingLineSeriesWithInitialDataLoadsCorrectly()
        {
            // Arrange
            var initialData = new[]
            {
                new PointD(1, 10),
                new PointD(2, 20),
                new PointD(3, 30)
            };

            // Act
            var series = new StreamingLineSeries(initialData, maxPointCount: 1000);

            // Assert
            Assert.Equal(3, series.PointCount);
            Assert.Equal(initialData, series.Data);
            Assert.False(series.IsEmpty);
        }

        [Fact]
        public void AppendPointSinglePointAddsSuccessfully()
        {
            // Arrange
            var series = new StreamingLineSeries();
            var pointsAddedEventFired = false;
            series.PointsAdded += (s, e) => pointsAddedEventFired = true;

            var newPoint = new PointD(1, 100);

            // Act
            series.AppendPoint(newPoint);

            // Assert
            Assert.Equal(1, series.PointCount);
            Assert.Contains(newPoint, series.Data);
            Assert.True(pointsAddedEventFired);
        }

        [Fact]
        public void AppendPointsMultiplePointsAddsBatch()
        {
            // Arrange
            var series = new StreamingLineSeries();
            StreamingDataEventArgs? lastEvent = null;
            series.PointsAdded += (s, e) => lastEvent = e;

            var newPoints = new[]
            {
                new PointD(1, 10),
                new PointD(2, 20),
                new PointD(3, 30)
            };

            // Act
            series.AppendPoints(newPoints);

            // Assert
            Assert.Equal(3, series.PointCount);
            Assert.Equal(newPoints, series.Data);
            Assert.NotNull(lastEvent);
            Assert.Equal(3, lastEvent!.PointsAdded);
            Assert.Equal(3, lastEvent.PointCount);
        }

        [Fact]
        public void MaxPointCountEnforcesLimitRemovesOldestPoints()
        {
            // Arrange
            var series = new StreamingLineSeries(maxPointCount: 3);
            StreamingDataEventArgs? lastRemovedEvent = null;
            series.PointsRemoved += (s, e) => lastRemovedEvent = e;

            // Act - Add more points than the limit
            for (var i = 0; i < 5; i++)
            {
                series.AppendPoint(new PointD(i, i * 10));
            }

            // Assert - Should keep only the last 3 points
            Assert.Equal(3, series.PointCount);
            Assert.Equal(
                new[]
                {
                    new PointD(2, 20),
                    new PointD(3, 30),
                    new PointD(4, 40)
                },
                series.Data);
            Assert.NotNull(lastRemovedEvent);
            Assert.True(lastRemovedEvent!.PointsRemoved > 0);
        }

        [Fact]
        public void RollingWindowDurationEnforcesTimeLimitRemovesOldPoints()
        {
            // Arrange
            var baseTime = DateTime.UtcNow;
            var series = new StreamingLineSeries(rollingWindow: TimeSpan.FromMinutes(30));
            StreamingDataEventArgs? lastRemovedEvent = null;
            series.PointsRemoved += (s, e) => lastRemovedEvent = e;

            // Act - Add points with different timestamps
            series.AppendPoint(new PointD((baseTime - TimeSpan.FromHours(1)).ToOADate(), 10)); // Old - should be removed
            series.AppendPoint(new PointD((baseTime - TimeSpan.FromMinutes(10)).ToOADate(), 20)); // Recent - should stay
            series.AppendPoint(new PointD(baseTime.ToOADate(), 30)); // Current - should stay

            // Assert
            Assert.Equal(2, series.PointCount); // Old point should be trimmed
            Assert.NotNull(lastRemovedEvent);
            Assert.Equal(1, lastRemovedEvent!.PointsRemoved);
        }

        [Fact]
        public void AppendRealTimePointWithCurrentTimeAddsCorrectly()
        {
            // Arrange
            var series = new StreamingLineSeries();
            var testTime = DateTime.UtcNow;

            // Act
            series.AppendRealTimePoint(42.5, testTime);

            // Assert
            Assert.Equal(1, series.PointCount);
            var addedPoint = series.Data[0];
            Assert.Equal(42.5, addedPoint.Y);

            // Check time is approximately correct (within 1 second tolerance)
            var pointTime = DateTime.FromOADate(addedPoint.X);
            Assert.True(Math.Abs((pointTime - testTime).TotalSeconds) < 1.0);
        }

        [Fact]
        public void AppendRealTimePointsMultipleBatchAddsAllCorrectly()
        {
            // Arrange
            var series = new StreamingLineSeries();
            var baseTime = DateTime.UtcNow;
            var testData = new[]
            {
                (baseTime, 10.0),
                (baseTime.AddSeconds(1), 20.0),
                (baseTime.AddSeconds(2), 30.0)
            };

            // Act
            series.AppendRealTimePoints(testData);

            // Assert
            Assert.Equal(3, series.PointCount);
            Assert.Equal(new[] { 10.0, 20.0, 30.0 }, series.Data.Select(p => p.Y).ToArray());
        }

        [Fact]
        public void TrimToWindowManualCallRemovesOldData()
        {
            // Arrange
            var series = new StreamingLineSeries();

            // Add some points
            for (var i = 0; i < 10; i++)
            {
                series.AppendPoint(new PointD(i, i));
            }

            // Now set a smaller limit
            series.MaxPointCount = 5;

            // Act
            series.TrimToWindow();

            // Assert
            Assert.Equal(5, series.PointCount);
            Assert.Equal(
                new[]
                {
                    new PointD(5, 5),
                    new PointD(6, 6),
                    new PointD(7, 7),
                    new PointD(8, 8),
                    new PointD(9, 9)
                },
                series.Data);
        }

        [Fact]
        public void GetRenderDataLargeDatasetAppliesResampling()
        {
            // Arrange - Create large dataset
            var series = new StreamingLineSeries();
            var largeDataset = Enumerable.Range(0, 5000)
                .Select(i => new PointD(i, Math.Sin(i * 0.01)))
                .ToArray();

            series.AppendPoints(largeDataset);

            // Act
            var renderData = series.GetRenderData(800); // 800px viewport

            // Assert
            Assert.True(renderData.Count < 5000); // Should be resampled
            Assert.True(renderData.Count > 100); // Should have reasonable detail
            Assert.Equal(largeDataset[0], renderData[0]); // Should preserve endpoints
            Assert.Equal(largeDataset[largeDataset.Length - 1], renderData[renderData.Count - 1]);
        }

        [Fact]
        public void OldestPointAgeWithDataReturnsCorrectAge()
        {
            // Arrange
            var series = new StreamingLineSeries();
            var oldTime = DateTime.UtcNow - TimeSpan.FromMinutes(10);
            var recentTime = DateTime.UtcNow;

            series.AppendPoint(new PointD(recentTime.ToOADate(), 20));
            series.AppendPoint(new PointD(oldTime.ToOADate(), 10));

            // Act
            var age = series.OldestPointAge;

            // Assert
            Assert.NotNull(age);
            Assert.True(Math.Abs((age!.Value - TimeSpan.FromMinutes(10)).TotalSeconds) <= 5.0);
        }

        [Fact]
        public void OldestPointAgeEmptyDataReturnsNull()
        {
            // Arrange
            var series = new StreamingLineSeries();

            // Act
            var age = series.OldestPointAge;

            // Assert
            Assert.Null(age);
        }

        [Fact]
        public void CreateRealTimeFactoryMethodConfiguresCorrectly()
        {
            // Arrange & Act
            var series = StreamingLineSeries.CreateRealTime(maxPoints: 5000, rollingWindow: TimeSpan.FromMinutes(45), title: "Test Streaming");

            // Assert
            Assert.Equal(5000, series.MaxPointCount);
            Assert.Equal(TimeSpan.FromMinutes(45), series.RollingWindowDuration);
            Assert.Equal("Test Streaming", series.Title);
            Assert.True(series.EnableAutoResampling);
            Assert.Equal(2000, series.AutoResampleThreshold);
            Assert.Equal(1.5, series.StrokeThickness);
        }

        [Fact]
        public void HighFrequencyStreamingPerformanceHandlesLargeVolume()
        {
            // Arrange
            var series = new StreamingLineSeries(maxPointCount: 5000);
            var random = new Random(42); // Deterministic for tests
            var totalPointsAdded = 0;

            // Act - Simulate high-frequency streaming
            var startTime = DateTime.UtcNow;
            for (var i = 0; i < 10000; i++)
            {
                var value = 50 + (25 * Math.Sin(i * 0.1)) + (5 * random.NextDouble());
                series.AppendRealTimePoint(value);
                totalPointsAdded++;
            }
            var elapsed = DateTime.UtcNow - startTime;

            // Assert - Performance characteristics
            Assert.True(series.PointCount <= 5000); // Respects max count
            Assert.True(series.PointCount > 1000); // Should have significant data
            Assert.Equal(10000, totalPointsAdded); // All points were processed
            Assert.True(elapsed < TimeSpan.FromSeconds(5)); // Should be fast

            // Verify data integrity
            Assert.NotEmpty(series.Data);
            var lastPoint = series.Data[series.Data.Count - 1];

            // Check time is approximately current (within 1 minute tolerance)
            var expectedTime = DateTime.UtcNow.ToOADate();
            var timeDifferenceInDays = Math.Abs(lastPoint.X - expectedTime);
            Assert.True(timeDifferenceInDays < TimeSpan.FromMinutes(1).TotalDays);
        }

        [Fact]
        public void EventsRaisingAddAndRemoveFiresCorrectly()
        {
            // Arrange
            var series = new StreamingLineSeries(maxPointCount: 3);
            var addEvents = new List<StreamingDataEventArgs>();
            var removeEvents = new List<StreamingDataEventArgs>();

            series.PointsAdded += (s, e) => addEvents.Add(e);
            series.PointsRemoved += (s, e) => removeEvents.Add(e);

            // Act
            series.AppendPoint(new PointD(1, 10)); // Add event
            series.AppendPoint(new PointD(2, 20)); // Add event
            series.AppendPoint(new PointD(3, 30)); // Add event
            series.AppendPoint(new PointD(4, 40)); // Add + Remove events (exceeds limit)

            // Assert
            Assert.Equal(4, addEvents.Count); // All additions recorded
            Assert.True(removeEvents.Count >= 1); // At least one removal

            var lastAddEvent = addEvents[addEvents.Count - 1];
            Assert.Equal(1, lastAddEvent.PointsAdded);
            Assert.Equal(3, lastAddEvent.PointCount); // Final count after trimming
        }

        [Fact]
        public void MaxPointCountSetToNullDisablesCountLimit()
        {
            // Arrange
            var series = new StreamingLineSeries(maxPointCount: 3);

            // Add points up to limit
            for (var i = 0; i < 5; i++)
            {
                series.AppendPoint(new PointD(i, i));
            }
            Assert.Equal(3, series.PointCount); // Should be limited

            // Act - Disable limit
            series.MaxPointCount = null;
            for (var i = 5; i < 10; i++)
            {
                series.AppendPoint(new PointD(i, i));
            }

            // Assert - Should now allow unlimited points
            Assert.Equal(8, series.PointCount); // 3 original + 5 new
        }

        [Fact]
        public void RangeCalculationWithStreamingDataReturnsCorrectRanges()
        {
            // Arrange
            var series = new StreamingLineSeries();
            var testData = new[]
            {
                new PointD(1, 10),
                new PointD(2, 5),
                new PointD(3, 15),
                new PointD(4, 20)
            };

            // Act
            series.AppendPoints(testData);

            // Assert
            var xRange = series.GetXRange();
            var yRange = series.GetYRange();

            Assert.Equal(1, xRange.Min);
            Assert.Equal(4, xRange.Max);
            Assert.Equal(5, yRange.Min);
            Assert.Equal(20, yRange.Max);
        }
    }
}