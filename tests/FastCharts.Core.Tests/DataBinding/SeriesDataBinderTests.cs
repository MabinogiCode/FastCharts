using System.Collections.Generic;
using FastCharts.Core.DataBinding;
using FastCharts.Core.Primitives;
using Xunit;

namespace FastCharts.Core.Tests.DataBinding
{
    public class SeriesDataBinderTests
    {
        [Fact]
        public void NullItemsSourceShouldEmptyTheSeries()
        {
            var stored = new List<PointD>();
            using var binder = new SeriesDataBinder(points => { stored.Clear(); stored.AddRange(points); }, () => stored.Count)
            {
                XPath = nameof(SensorReading.Time),
                YPath = nameof(SensorReading.Temperature),
                ItemsSource = new List<SensorReading>
                {
                    new() { Time = System.DateTime.FromOADate(1), Temperature = 2 },
                    new() { Time = System.DateTime.FromOADate(3), Temperature = 4 },
                },
            };
            Assert.Equal(2, stored.Count);

            binder.ItemsSource = null;

            Assert.Empty(stored);
        }
    }
}
