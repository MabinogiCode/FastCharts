using System.Collections.Generic;
using FastCharts.Core.Legend;
using FastCharts.Core.Series;
using Xunit;

namespace FastCharts.Core.Tests
{
    public class LegendModelHeatmapTests
    {
        [Fact]
        public void LegendShouldSkipHeatmapSeries()
        {
            var legend = new LegendModel();
            var line = new LineSeries(new[] { 1.0, 2.0 }) { Title = "Line" };
            var heatmap = new HeatmapSeries(new[] { 1.0 }, 1, 1, 0, 1, 0, 1) { Title = "Heat" };

            legend.SyncFromSeries(new List<SeriesBase> { heatmap, line });

            var item = Assert.Single(legend.Items);
            Assert.Equal("Line", item.Title);
        }
    }
}
