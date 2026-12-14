using System.Collections.Generic;
using FastCharts.Core;
using FastCharts.Core.Series;
using Xunit;

namespace FastCharts.Core.Tests.Series
{
    /// <summary>
    /// Tests for v1.2 styling additions: markers, smoothing, quick-plot kinds.
    /// </summary>
    public class LineSeriesStylingTests
    {
        [Fact]
        public void LineSeriesMarkerDefaultsAreSensible()
        {
            var series = new LineSeries();

            Assert.False(series.ShowMarkers);
            Assert.Equal(5.0, series.MarkerSize);
            Assert.Equal(MarkerShape.Circle, series.MarkerShape);
            Assert.Equal(LineSmoothing.None, series.Smoothing);
        }

        [Fact]
        public void ObservableLineSeriesInheritsMarkerProperties()
        {
            using var series = new FastCharts.Core.DataBinding.Series.ObservableLineSeries
            {
                ShowMarkers = true,
                MarkerShape = MarkerShape.Diamond
            };

            LineSeries asBase = series;
            Assert.True(asBase.ShowMarkers);
            Assert.Equal(MarkerShape.Diamond, asBase.MarkerShape);
        }

        [Fact]
        public void MarkerShapeHasExtendedShapes()
        {
            // Extended in 1.2 — values must stay stable for the renderer contract
            Assert.Equal(0, ((int)MarkerShape.Circle));
            Assert.Equal(1, ((int)MarkerShape.Square));
            Assert.Equal(2, ((int)MarkerShape.Triangle));
            Assert.Equal(3, ((int)MarkerShape.Diamond));
            Assert.Equal(4, ((int)MarkerShape.Cross));
            Assert.Equal(5, ((int)MarkerShape.Plus));
        }

        [Theory]
        [InlineData(ChartKind.Line, typeof(LineSeries))]
        [InlineData(ChartKind.Area, typeof(AreaSeries))]
        [InlineData(ChartKind.Scatter, typeof(ScatterSeries))]
        [InlineData(ChartKind.Bar, typeof(BarSeries))]
        [InlineData(ChartKind.StepLine, typeof(StepLineSeries))]
        public void AddSeriesWithChartKindCreatesRequestedSeriesType(ChartKind kind, System.Type expectedType)
        {
            using var model = new ChartModel();
            var data = new Dictionary<double, double> { [2] = 20, [1] = 10 };

            var series = model.AddSeries(data, kind, "S");

            Assert.IsType(expectedType, series);
            Assert.Equal("S", series.Title);
            Assert.Contains(series, model.Series);
        }

        [Fact]
        public void AddSeriesWithChartKindSortsByX()
        {
            using var model = new ChartModel();
            var data = new Dictionary<double, double> { [3] = 3, [1] = 1, [2] = 2 };

            var series = (ScatterSeries)model.AddSeries(data, ChartKind.Scatter);

            Assert.Equal(1, series.Data[0].X);
            Assert.Equal(3, series.Data[2].X);
        }
    }
}
