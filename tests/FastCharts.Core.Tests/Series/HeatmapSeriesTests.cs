using System;
using FastCharts.Core.Helpers;
using FastCharts.Core.Series;
using FluentAssertions;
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

            series.GetValue(0, 1).Should().Be(2.0);
            series.GetValue(2, 0).Should().Be(5.0);
            series.Columns.Should().Be(2);
            series.Rows.Should().Be(3);
        }

        [Fact]
        public void HeatmapShouldCopyItsInput()
        {
            var values = new[] { 1.0, 2.0 };
            var series = new HeatmapSeries(values, 2, 1, 0, 1, 0, 1);

            values[0] = 99;

            series.GetValue(0, 0).Should().Be(1.0);
        }

        [Fact]
        public void HeatmapShouldReportGridExtentAsRanges()
        {
            var ok = Grid2By3().TryGetRanges(out var x, out var y);

            ok.Should().BeTrue();
            x.Min.Should().Be(0);
            x.Max.Should().Be(2);
            y.Min.Should().Be(10);
            y.Max.Should().Be(13);
        }

        [Fact]
        public void ValueRangeShouldSkipNaNAndInfinity()
        {
            var series = new HeatmapSeries(new[] { double.NaN, 4.0, double.PositiveInfinity, -2.0 }, 2, 2, 0, 1, 0, 1);

            series.TryGetValueRange(out var range).Should().BeTrue();

            range.Min.Should().Be(-2.0);
            range.Max.Should().Be(4.0);
        }

        [Fact]
        public void ValueRangeShouldBeUnavailableWhenAllCellsAreNaN()
        {
            var series = new HeatmapSeries(new[] { double.NaN, double.NaN }, 2, 1, 0, 1, 0, 1);

            series.TryGetValueRange(out _).Should().BeFalse();
        }

        [Fact]
        public void SetValuesShouldReplaceCellsAndRaiseChanged()
        {
            var series = Grid2By3();
            var raised = 0;
            series.Changed += (_, _) => raised++;

            series.SetValues(new[] { 0.0, 0.0, 0.0, 0.0, 0.0, 9.0 });

            series.GetValue(2, 1).Should().Be(9.0);
            raised.Should().Be(1);
        }

        [Fact]
        public void SetValuesShouldRejectAWrongSize()
        {
            Action act = () => Grid2By3().SetValues(new[] { 1.0 });

            act.Should().Throw<ArgumentException>();
        }

        [Theory]
        [InlineData(1, 1, 0, 1)]
        [InlineData(0, 1, 5, 5)]
        [InlineData(double.NaN, 1, 0, 1)]
        public void HeatmapShouldRejectAnInvalidExtent(double xMin, double xMax, double yMin, double yMax)
        {
            Action act = () => new HeatmapSeries(new[] { 1.0 }, 1, 1, xMin, xMax, yMin, yMax);

            act.Should().Throw<ArgumentException>();
        }

        [Fact]
        public void HeatmapShouldRejectMismatchedValueCount()
        {
            Action act = () => new HeatmapSeries(new[] { 1.0, 2.0, 3.0 }, 2, 2, 0, 1, 0, 1);

            act.Should().Throw<ArgumentException>();
        }

        [Fact]
        public void AddHeatmapShouldFitColorRangeAndAxes()
        {
            var model = new ChartModel();

            model.AddHeatmap(new[] { 1.0, 5.0, 3.0, 9.0 }, 2, 2, 0, 2, 0, 2, "Density");

            model.ColorAxis.Range.Min.Should().Be(1.0);
            model.ColorAxis.Range.Max.Should().Be(9.0);
            model.XAxis.VisibleRange.Min.Should().BeLessThanOrEqualTo(0);
            model.XAxis.VisibleRange.Max.Should().BeGreaterThanOrEqualTo(2);
        }

        [Fact]
        public void ColorBarShouldReserveRoomOnlyWhileAHeatmapIsVisible()
        {
            var model = new ChartModel();
            var before = PlotLayout.Compute(model, 800, 600);
            PlotLayout.HasColorBar(model).Should().BeFalse();

            var heatmap = model.AddHeatmap(new[] { 1.0 }, 1, 1, 0, 1, 0, 1);
            var with = PlotLayout.Compute(model, 800, 600);

            PlotLayout.HasColorBar(model).Should().BeTrue();
            with.Width.Should().BeApproximately(before.Width - PlotLayout.ColorBarReservedWidth, 1e-9);

            heatmap.IsVisible = false;
            PlotLayout.HasColorBar(model).Should().BeFalse();
        }
    }
}
