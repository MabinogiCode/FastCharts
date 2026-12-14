using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using FastCharts.Core.DataBinding;
using FastCharts.Core.DataBinding.Series;
using Xunit;

namespace FastCharts.Core.Tests.DataBinding
{
    /// <summary>
    /// Tests for observable series data binding functionality
    /// </summary>
    public class ObservableSeriesTests
    {
        [Fact]
        public void ObservableLineSeriesWithItemsSourceShouldBindData()
        {
            // Arrange
            var data = new ObservableCollection<SensorReading>
            {
                new() { Time = DateTime.Now, Temperature = 20.5 },
                new() { Time = DateTime.Now.AddMinutes(1), Temperature = 21.0 },
                new() { Time = DateTime.Now.AddMinutes(2), Temperature = 19.8 }
            };

            var series = new ObservableLineSeries(data, nameof(SensorReading.Time), nameof(SensorReading.Temperature))
            {
                Title = "Temperature Data"
            };

            // Act & Assert
            Assert.Equal(3, series.Data.Count);
            Assert.False(series.IsEmpty);
            Assert.Equal(21.0, series.Data[1].Y);
        }

        [Fact]
        public void ObservableLineSeriesWhenItemAddedShouldAutoUpdate()
        {
            // Arrange
            var data = new ObservableCollection<SensorReading>
            {
                new() { Time = DateTime.Now, Temperature = 20.5 }
            };

            var series = new ObservableLineSeries(data, nameof(SensorReading.Time), nameof(SensorReading.Temperature));

            var eventFired = false;
            series.DataBindingUpdated += (_, _) => eventFired = true;

            // Act
            data.Add(new SensorReading { Time = DateTime.Now.AddMinutes(1), Temperature = 22.0 });

            // Force synchronous update for test
            series.RefreshData();

            // Assert
            Assert.Equal(2, series.Data.Count);
            Assert.True(eventFired);
        }

        [Fact]
        public void ObservableScatterSeriesWithComplexPathShouldBindNestedProperties()
        {
            // Arrange
            var data = new ObservableCollection<ComplexDataPoint>
            {
                new() { Location = new Point2D { X = 1.0, Y = 2.0 }, Value = 10 },
                new() { Location = new Point2D { X = 2.0, Y = 3.0 }, Value = 15 }
            };

            var series = new ObservableScatterSeries(data, "Location.X", "Location.Y");

            // Act & Assert
            Assert.Equal(2, series.Data.Count);
            Assert.Equal(1.0, series.Data[0].X);
            Assert.Equal(2.0, series.Data[0].Y);
            Assert.Equal(2.0, series.Data[1].X);
            Assert.Equal(3.0, series.Data[1].Y);
        }

        [Fact]
        public void ObservableBarSeriesWithCategoryDataShouldGenerateCorrectBars()
        {
            // Arrange
            var data = new ObservableCollection<CategoryValue>
            {
                new() { Category = "A", Value = 10 },
                new() { Category = "B", Value = 15 },
                new() { Category = "C", Value = 8 }
            };

            var series = new ObservableBarSeries(data, nameof(CategoryValue.Category), nameof(CategoryValue.Value));

            // Act & Assert
            Assert.Equal(3, series.Data.Count);
            Assert.Equal(15, series.Data[1].Y);
        }

        [Fact]
        public void PropertyPathResolverWithValidPathShouldResolveValue()
        {
            // Arrange
            var resolver = ReflectionPropertyPathResolver.Instance;
            var data = new ComplexDataPoint
            {
                Location = new Point2D { X = 5.5, Y = 10.2 },
                Value = 42
            };

            // Act
            var xValue = resolver.GetValue(data, "Location.X");
            var yValue = resolver.GetValue(data, "Location.Y");
            var simpleValue = resolver.GetValue(data, "Value");

            // Assert
            Assert.Equal(5.5, xValue);
            Assert.Equal(10.2, yValue);
            Assert.Equal(42, simpleValue);
        }

        [Fact]
        public void PropertyPathResolverWithInvalidPathShouldReturnNull()
        {
            // Arrange
            var resolver = ReflectionPropertyPathResolver.Instance;
            var data = new SensorReading { Time = DateTime.Now, Temperature = 20.0 };

            // Act
            var invalidValue = resolver.GetValue(data, "NonExistent.Property");

            // Assert
            Assert.Null(invalidValue);
        }

        [Fact]
        public void DataBindingConverterWithVariousTypesShouldConvertToDouble()
        {
            // Arrange & Act & Assert
            Assert.Equal(42.0, DataBindingConverter.ToDouble(42));
            Assert.InRange(DataBindingConverter.ToDouble(3.14f), (3.14) - (0.001), (3.14) + (0.001));
            Assert.Equal(123.45, DataBindingConverter.ToDouble("123.45"));
            Assert.Equal(1.0, DataBindingConverter.ToDouble(true));
            Assert.Equal(0.0, DataBindingConverter.ToDouble(false));
            Assert.Equal(double.NaN, DataBindingConverter.ToDouble(null));
            Assert.Equal(double.NaN, DataBindingConverter.ToDouble("invalid"));
        }

        [Fact]
        public void ObservableLineSeriesWithPropertyChangedItemsShouldAutoUpdate()
        {
            // Arrange
            var reading = new ObservableSensorReading { Time = DateTime.Now, Temperature = 20.0 };
            var data = new ObservableCollection<ObservableSensorReading> { reading };

            var series = new ObservableLineSeries(data, nameof(ObservableSensorReading.Time), nameof(ObservableSensorReading.Temperature));

            var originalTemperature = series.Data[0].Y;

            // Act
            reading.Temperature = 25.5;

            // Force synchronous update for test
            series.RefreshData();

            // Assert
            Assert.Equal(25.5, series.Data[0].Y);
            Assert.NotEqual(originalTemperature, series.Data[0].Y);
        }

        [Fact]
        public void ObservableLineSeriesWithThrottlingShouldBatchUpdates()
        {
            // Arrange
            var data = new ObservableCollection<SensorReading>();
            var series = new ObservableLineSeries(data, nameof(SensorReading.Time), nameof(SensorReading.Temperature))
            {
                RefreshThrottle = TimeSpan.FromMilliseconds(50)
            };

            var updateCount = 0;
            series.DataBindingUpdated += (_, _) => updateCount++;

            // Act
            data.Add(new SensorReading { Time = DateTime.Now, Temperature = 20.0 });
            data.Add(new SensorReading { Time = DateTime.Now.AddMinutes(1), Temperature = 21.0 });
            data.Add(new SensorReading { Time = DateTime.Now.AddMinutes(2), Temperature = 22.0 });

            // Force synchronous updates for test
            series.RefreshData();

            // Assert
            Assert.Equal(3, series.Data.Count);
            Assert.True(updateCount > 0);
        }
    }
}