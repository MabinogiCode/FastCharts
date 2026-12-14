using System.Collections.Generic;
using System.Linq;
using FastCharts.Core;
using FastCharts.Core.Extensions;
using FastCharts.Core.Series;
using Xunit;

namespace FastCharts.Core.Tests.Series
{
    /// <summary>
    /// KISS API tests: a nice curve from a plain Dictionary&lt;double, double&gt;
    /// must be a one-liner with zero decisions to make.
    /// </summary>
    public class QuickPlotApiTests
    {
        [Fact]
        public void AddSeriesFromDictionaryPlotsSortedCurveAndAutoFits()
        {
            using var model = new ChartModel();
            var data = new Dictionary<double, double>
            {
                [3] = 30,
                [1] = 10,
                [2] = 20
            };

            var series = model.AddSeries(data, "Mesures");

            Assert.Contains(series, model.Series);
            Assert.Equal("Mesures", series.Title);
            var xs = series.Data.Select(p => p.X).ToArray();
            Assert.Equal(xs.OrderBy(x => x), xs);
            Assert.Equal(3, series.Data.Count);

            // Auto-fit happened: axes cover the data
            Assert.True(model.XAxis.DataRange.Min <= 1);
            Assert.True(model.XAxis.DataRange.Max >= 3);
            Assert.True(model.YAxis.DataRange.Max >= 30);
        }

        [Fact]
        public void AddSeriesFromValuesUsesIndexAsX()
        {
            using var model = new ChartModel();

            var series = model.AddSeries(new[] { 5.0, 7.0, 6.0 });

            Assert.Equal(3, series.Data.Count);
            Assert.Equal(0, series.Data[0].X);
            Assert.Equal(2, series.Data[2].X);
            Assert.Equal(7.0, series.Data[1].Y);
        }

        [Fact]
        public void LineSeriesFromDictionarySortsByX()
        {
            var dict = new Dictionary<double, double> { [10] = 1, [5] = 2, [7.5] = 3 };

            var series = new LineSeries(dict);

            Assert.Equal(new[] { 5.0, 7.5, 10.0 }, series.Data.Select(p => p.X).ToArray());
        }

        [Fact]
        public void ToLineSeriesFromDictionaryIsRenderable()
        {
            var dict = new Dictionary<double, double> { [0] = 1, [1] = 4 };

            var series = dict.ToLineSeries("Quick");

            Assert.IsAssignableFrom<SeriesBase>(series);
            Assert.Equal("Quick", series.Title);
            Assert.Equal(2, series.GetRenderData(800).Count);
        }

        [Fact]
        public void ToLineSeriesFromValuesIsRenderable()
        {
            var series = new[] { 1.0, 2.0, 3.0 }.ToLineSeries();

            Assert.Equal(3, series.Data.Count);
            Assert.False(series.IsEmpty);
        }

        [Fact]
        public void LineSeriesFromNullEnumerablesAreEmptyNotBroken()
        {
            Assert.True(new LineSeries((IEnumerable<KeyValuePair<double, double>>)null!).IsEmpty);
            Assert.True(new LineSeries((IEnumerable<double>)null!).IsEmpty);
        }
    }
}
