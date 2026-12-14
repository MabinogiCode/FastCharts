using System;
using System.Collections.ObjectModel;
using System.Threading;
using FastCharts.Core;
using FastCharts.Core.DataBinding;
using FastCharts.Core.DataBinding.Series;
using FastCharts.Core.Series;
using Xunit;

namespace FastCharts.Core.Tests.DataBinding
{
    /// <summary>
    /// End-to-end MVVM tests: observable series must be real chart series
    /// (addable to ChartModel, visible to renderers and range calculation).
    /// </summary>
    public class ObservableSeriesChartIntegrationTests
    {
        [Fact]
        public void ObservableLineSeriesIsARenderableSeries()
        {
            var series = new ObservableLineSeries();

            Assert.IsAssignableFrom<SeriesBase>(series);
            Assert.IsAssignableFrom<LineSeries>(series);
        }

        [Fact]
        public void ObservableScatterSeriesIsARenderableSeries()
        {
            Assert.IsAssignableFrom<ScatterSeries>(new ObservableScatterSeries());
        }

        [Fact]
        public void ObservableBarSeriesIsARenderableSeries()
        {
            Assert.IsAssignableFrom<BarSeries>(new ObservableBarSeries());
        }

        [Fact]
        public void ObservableLineSeriesCanBeAddedToChartModelAndDrivesDataRange()
        {
            using var model = new ChartModel();
            var source = new ObservableCollection<SensorReading>
            {
                new() { Time = DateTime.FromOADate(10), Temperature = 5.0 },
                new() { Time = DateTime.FromOADate(20), Temperature = 15.0 }
            };

            using var series = new ObservableLineSeries(source, nameof(SensorReading.Time), nameof(SensorReading.Temperature));
            model.AddSeries(series);

            Assert.Contains(series, model.Series);
            Assert.True(model.YAxis.DataRange.Min <= 5.0);
            Assert.True(model.YAxis.DataRange.Max >= 15.0);
        }

        [Fact]
        public void ObservableLineSeriesCollectionChangeUpdatesRenderDataWithoutManualRefresh()
        {
            var source = new ObservableCollection<SensorReading>
            {
                new() { Time = DateTime.FromOADate(1), Temperature = 1.0 }
            };

            using var series = new ObservableLineSeries(source, nameof(SensorReading.Time), nameof(SensorReading.Temperature));

            // Default RefreshThrottle is zero => synchronous refresh on collection change
            source.Add(new SensorReading { Time = DateTime.FromOADate(2), Temperature = 2.0 });

            Assert.Equal(2, series.Data.Count);
            Assert.Equal(2, series.GetRenderData(800).Count);
        }

        [Fact]
        public void ObservableLineSeriesItemAddedAfterSubscriptionIsTrackedForPropertyChanges()
        {
            var source = new ObservableCollection<ObservableSensorReading>
            {
                new() { Time = DateTime.FromOADate(1), Temperature = 1.0 }
            };

            using var series = new ObservableLineSeries(source, nameof(ObservableSensorReading.Time), nameof(ObservableSensorReading.Temperature));

            var lateItem = new ObservableSensorReading { Time = DateTime.FromOADate(2), Temperature = 2.0 };
            source.Add(lateItem);

            // Mutating the late-added item must trigger a rebind
            lateItem.Temperature = 42.0;

            Assert.Equal(2, series.Data.Count);
            Assert.Equal(42.0, series.Data[1].Y);
        }

        [Fact]
        public void ObservableLineSeriesRemovedItemStopsTriggeringUpdates()
        {
            var item = new ObservableSensorReading { Time = DateTime.FromOADate(1), Temperature = 1.0 };
            var source = new ObservableCollection<ObservableSensorReading> { item };

            using var series = new ObservableLineSeries(source, nameof(ObservableSensorReading.Time), nameof(ObservableSensorReading.Temperature));

            source.Remove(item);
            var updates = 0;
            series.DataBindingUpdated += (_, _) => updates++;

            item.Temperature = 99.0; // Must not trigger anything anymore

            Assert.Equal(0, updates);
            Assert.Empty(series.Data);
        }

        [Fact]
        public void ObservableLineSeriesWithThrottleCoalescesBurstsIntoSingleRefresh()
        {
            var source = new ObservableCollection<SensorReading>();
            using var series = new ObservableLineSeries(source, nameof(SensorReading.Time), nameof(SensorReading.Temperature))
            {
                RefreshThrottle = TimeSpan.FromMilliseconds(50)
            };

            var updates = 0;
            series.DataBindingUpdated += (_, _) => Interlocked.Increment(ref updates);

            for (var i = 0; i < 10; i++)
            {
                source.Add(new SensorReading { Time = DateTime.FromOADate(i), Temperature = i });
            }

            // Wait past the throttle window for the coalesced refresh to land
            Assert.True(SpinWait.SpinUntil(() => Volatile.Read(ref updates) > 0, TimeSpan.FromSeconds(2)));

            Assert.Equal(1, Volatile.Read(ref updates));
            Assert.Equal(10, series.Data.Count);
        }

        [Fact]
        public void ObservableLineSeriesAutoRefreshDisabledDoesNotUpdateUntilManualRefresh()
        {
            var source = new ObservableCollection<SensorReading>
            {
                new() { Time = DateTime.FromOADate(1), Temperature = 1.0 }
            };

            using var series = new ObservableLineSeries(source, nameof(SensorReading.Time), nameof(SensorReading.Temperature))
            {
                AutoRefresh = false
            };

            source.Add(new SensorReading { Time = DateTime.FromOADate(2), Temperature = 2.0 });
            Assert.Single(series.Data);

            series.RefreshData();
            Assert.Equal(2, series.Data.Count);
        }
    }
}
