using System;
using FastCharts.Core.Helpers;
using FastCharts.Core.Series;
using Xunit;

namespace FastCharts.Core.Tests.Series
{
    public class HeatmapSeriesTests
    {
        private static HeatmapSeries Grid2By3()
        {
            // 2 columns x 3 rows, row-major, row 0 = lowest Y
            return new HeatmapSeries(new[] { 1.0, 2.0, 3.0, 4.0, 5.0, 6.0 }, 2, 3, 0, 2, 10, 13);
        }

        [Fact]
        public void HeatmapShouldExposeCellsRowMajor()
        {
            var series = Grid2By3();

            Assert.Equal(2.0, series.GetValue(0, 1));
            Assert.Equal(5.0, series.GetValue(2, 0));
            Assert.Equal(2, series.Columns);
            Assert.Equal(3, series.Rows);
        }

        [Fact]
        public void HeatmapShouldCopyItsInput()
        {
            var values = new[] { 1.0, 2.0 };
            var series = new HeatmapSeries(values, 2, 1, 0, 1, 0, 1);

            values[0] = 99;

            Assert.Equal(1.0, series.GetValue(0, 0));
        }

        [Fact]
        public void HeatmapShouldReportGridExtentAsRanges()
        {
            var ok = Grid2By3().TryGetRanges(out var x, out var y);

            Assert.True(ok);
            Assert.Equal(0, x.Min);
            Assert.Equal(2, x.Max);
            Assert.Equal(10, y.Min);
            Assert.Equal(13, y.Max);
        }

        [Fact]
        public void ValueRangeShouldSkipNaNAndInfinity()
        {
            var series = new HeatmapSeries(new[] { double.NaN, 4.0, double.PositiveInfinity, -2.0 }, 2, 2, 0, 1, 0, 1);

            Assert.True(series.TryGetValueRange(out var range));

            Assert.Equal(-2.0, range.Min);
            Assert.Equal(4.0, range.Max);
        }

        [Fact]
        public void ValueRangeShouldBeUnavailableWhenAllCellsAreNaN()
        {
            var series = new HeatmapSeries(new[] { double.NaN, double.NaN }, 2, 1, 0, 1, 0, 1);

            Assert.False(series.TryGetValueRange(out _));
        }

        [Fact]
        public void SetValuesShouldReplaceCellsAndRaiseChanged()
        {
            var series = Grid2By3();
            var raised = 0;
            series.Changed += (_, _) => raised++;

            series.SetValues(new[] { 0.0, 0.0, 0.0, 0.0, 0.0, 9.0 });

            Assert.Equal(9.0, series.GetValue(2, 1));
            Assert.Equal(1, raised);
        }

        [Fact]
        public void SetValuesShouldRejectAWrongSize()
        {
            Action act = () => Grid2By3().SetValues(new[] { 1.0 });

            Assert.Throws<ArgumentException>(act);
        }

        [Theory]
        [InlineData(1, 1, 0, 1)]
        [InlineData(0, 1, 5, 5)]
        [InlineData(double.NaN, 1, 0, 1)]
        public void HeatmapShouldRejectAnInvalidExtent(double xMin, double xMax, double yMin, double yMax)
        {
            Action act = () => new HeatmapSeries(new[] { 1.0 }, 1, 1, xMin, xMax, yMin, yMax);

            Assert.Throws<ArgumentException>(act);
        }

        [Fact]
        public void HeatmapShouldRejectMismatchedValueCount()
        {
            Action act = () => new HeatmapSeries(new[] { 1.0, 2.0, 3.0 }, 2, 2, 0, 1, 0, 1);

            Assert.Throws<ArgumentException>(act);
        }

        [Fact]
        public void AddHeatmapShouldFitColorRangeAndAxes()
        {
            var model = new ChartModel();

            model.AddHeatmap(new[] { 1.0, 5.0, 3.0, 9.0 }, 2, 2, 0, 2, 0, 2, "Density");

            Assert.Equal(1.0, model.ColorAxis.Range.Min);
            Assert.Equal(9.0, model.ColorAxis.Range.Max);
            Assert.True(model.XAxis.VisibleRange.Min <= 0);
            Assert.True(model.XAxis.VisibleRange.Max >= 2);
        }

        [Fact]
        public void ColorBarShouldReserveRoomOnlyWhileAHeatmapIsVisible()
        {
            var model = new ChartModel();
            var before = PlotLayout.Compute(model, 800, 600);
            Assert.False(PlotLayout.HasColorBar(model));

            var heatmap = model.AddHeatmap(new[] { 1.0 }, 1, 1, 0, 1, 0, 1);
            var with = PlotLayout.Compute(model, 800, 600);

            Assert.True(PlotLayout.HasColorBar(model));
            Assert.InRange(with.Width, (before.Width - PlotLayout.ColorBarReservedWidth) - (1e-9), (before.Width - PlotLayout.ColorBarReservedWidth) + (1e-9));

            heatmap.IsVisible = false;
            Assert.False(PlotLayout.HasColorBar(model));
        }
    }
}
