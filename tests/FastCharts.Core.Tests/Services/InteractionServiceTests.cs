using System;
using FastCharts.Core.Axes;
using FastCharts.Core.Interaction;
using FastCharts.Core.Primitives;
using FastCharts.Core.Services;
using Xunit;

namespace FastCharts.Core.Tests.Services
{
    public class InteractionServiceTests
    {
        [Fact]
        public void InteractionServiceZoomAtValidParametersUpdatesAxes()
        {
            // Arrange
            var service = new InteractionService();
            var xAxis = new NumericAxis();
            var yAxis = new NumericAxis();
            xAxis.VisibleRange = new FRange(0, 10);
            yAxis.VisibleRange = new FRange(0, 10);

            // Act: scale > 1 zooms in (matching IViewport.Zoom)
            service.ZoomAt(xAxis, yAxis, null, 2.0, 2.0, 5, 5);

            // Assert
            Assert.True(xAxis.VisibleRange.Size < 10); // Should be zoomed in
            Assert.True(yAxis.VisibleRange.Size < 10); // Should be zoomed in
        }

        [Fact]
        public void InteractionServiceZoomAtScaleBelowOneZoomsOut()
        {
            // Arrange
            var service = new InteractionService();
            var xAxis = new NumericAxis();
            var yAxis = new NumericAxis();
            xAxis.VisibleRange = new FRange(0, 10);
            yAxis.VisibleRange = new FRange(0, 10);

            // Act: scale < 1 zooms out
            service.ZoomAt(xAxis, yAxis, null, 0.5, 0.5, 5, 5);

            // Assert
            Assert.InRange(xAxis.VisibleRange.Size, 20.0 - 1e-9, 20.0 + 1e-9);
            Assert.InRange(yAxis.VisibleRange.Size, 20.0 - 1e-9, 20.0 + 1e-9);
        }

        [Theory]
        [InlineData(0.0, 1.0, 5.0, 5.0)] // Zero zoom factor X
        [InlineData(1.0, 0.0, 5.0, 5.0)] // Zero zoom factor Y
        [InlineData(-1.0, 1.0, 5.0, 5.0)] // Negative zoom factor X
        [InlineData(1.0, -1.0, 5.0, 5.0)] // Negative zoom factor Y
        [InlineData(1.0, 1.0, double.NaN, 5.0)] // NaN center X
        [InlineData(1.0, 1.0, 5.0, double.NaN)] // NaN center Y
        public void InteractionServiceZoomAtInvalidParametersThrowsArgumentException(
            double factorX, double factorY, double centerX, double centerY)
        {
            // Arrange
            var service = new InteractionService();
            var xAxis = new NumericAxis();
            var yAxis = new NumericAxis();

            // Act & Assert
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                service.ZoomAt(xAxis, yAxis, null, factorX, factorY, centerX, centerY));
        }

        [Fact]
        public void InteractionServicePanValidParametersUpdatesAxes()
        {
            // Arrange
            var service = new InteractionService();
            var xAxis = new NumericAxis();
            var yAxis = new NumericAxis();
            xAxis.VisibleRange = new FRange(0, 10);
            yAxis.VisibleRange = new FRange(0, 10);

            // Act
            service.Pan(xAxis, yAxis, null, 5, -3);

            // Assert
            Assert.Equal(new FRange(5, 15), xAxis.VisibleRange);
            Assert.Equal(new FRange(-3, 7), yAxis.VisibleRange);
        }

        [Theory]
        [InlineData(double.NaN, 0.0)] // NaN delta X
        [InlineData(0.0, double.NaN)] // NaN delta Y
        [InlineData(double.PositiveInfinity, 0.0)] // Infinite delta X
        [InlineData(0.0, double.NegativeInfinity)] // Infinite delta Y
        public void InteractionServicePanInvalidParametersThrowsArgumentException(
            double deltaX, double deltaY)
        {
            // Arrange
            var service = new InteractionService();
            var xAxis = new NumericAxis();
            var yAxis = new NumericAxis();

            // Act & Assert
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                service.Pan(xAxis, yAxis, null, deltaX, deltaY));
        }

        [Fact]
        public void InteractionServiceZoomAtWithSecondaryYAxisUpdatesBothYAxes()
        {
            // Arrange
            var service = new InteractionService();
            var xAxis = new NumericAxis();
            var yAxis = new NumericAxis();
            var yAxisSecondary = new NumericAxis();

            xAxis.VisibleRange = new FRange(0, 10);
            yAxis.VisibleRange = new FRange(0, 10);
            yAxisSecondary.VisibleRange = new FRange(0, 10);

            // Act
            service.ZoomAt(xAxis, yAxis, yAxisSecondary, 2.0, 2.0, 5, 5);

            // Assert
            Assert.Equal(yAxis.VisibleRange, yAxisSecondary.VisibleRange);
        }

        [Fact]
        public void InteractionServiceZoomAtOnLogarithmicAxisZoomsInLogSpace()
        {
            // Arrange
            var service = new InteractionService();
            var xAxis = new LogarithmicAxis();
            var yAxis = new LogarithmicAxis();
            xAxis.SetVisibleRange(1, 1000);
            yAxis.SetVisibleRange(1, 1000);

            // Act: zoom in by 2x around geometric center sqrt(1000) ~= 31.62
            var center = Math.Sqrt(1000.0);
            service.ZoomAt(xAxis, yAxis, null, 2.0, 2.0, center, center);

            // Assert: remains strictly positive and shrinks in log space
            Assert.True(xAxis.VisibleRange.Min > 1.0);
            Assert.True(xAxis.VisibleRange.Max < 1000.0);
            Assert.True(yAxis.VisibleRange.Min > 1.0);
            Assert.True(yAxis.VisibleRange.Max < 1000.0);
        }
    }
}