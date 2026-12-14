using System;
using FastCharts.Core.Factories;
using FastCharts.Core.Services;
using FastCharts.Core.Axes;
using FastCharts.Core.Themes.BuiltIn;
using Xunit;

namespace FastCharts.Core.Tests
{
    /// <summary>
    /// Tests for ChartModel factory
    /// </summary>
    public class ChartModelFactoryTests
    {
        private readonly IDataRangeCalculatorService _dataRangeService;
        private readonly IInteractionService _interactionService;
        private readonly ILegendSyncService _legendSyncService;
        private readonly IAxisManagementService _axisManagementService;
        private readonly ChartModelFactory _factory;

        public ChartModelFactoryTests()
        {
            _dataRangeService = new DataRangeCalculatorService();
            _interactionService = new InteractionService();
            _legendSyncService = new LegendSyncService();
            _axisManagementService = new AxisManagementService();
            _factory = new ChartModelFactory(_dataRangeService, _interactionService, _legendSyncService, _axisManagementService);
        }

        [Fact]
        public void ConstructorWithNullServiceThrowsArgumentNullException()
        {
            // Act & Assert
            var act1 = () => new ChartModelFactory(null!, _interactionService, _legendSyncService, _axisManagementService);
            var act2 = () => new ChartModelFactory(_dataRangeService, null!, _legendSyncService, _axisManagementService);
            var act3 = () => new ChartModelFactory(_dataRangeService, _interactionService, null!, _axisManagementService);
            var act4 = () => new ChartModelFactory(_dataRangeService, _interactionService, _legendSyncService, null!);

            Assert.Throws<ArgumentNullException>(act1);
            Assert.Throws<ArgumentNullException>(act2);
            Assert.Throws<ArgumentNullException>(act3);
            Assert.Throws<ArgumentNullException>(act4);
        }

        [Fact]
        public void CreateDefaultReturnsConfiguredChartModel()
        {
            // Act
            var model = _factory.CreateDefault();

            // Assert
            Assert.NotNull(model);
            Assert.NotNull(model.XAxis);
            Assert.NotNull(model.YAxis);
            Assert.Empty(model.Series);
            Assert.Equal("Chart", model.Title);
        }

        [Fact]
        public void CreateWithConfigurationWithNullConfigurationThrowsArgumentNullException()
        {
            // Act & Assert
            var act = () => _factory.CreateWithConfiguration(null!);
            Assert.Throws<ArgumentNullException>(act);
        }

        [Fact]
        public void CreateWithConfigurationWithValidConfigurationAppliesSettings()
        {
            // Arrange
            var config = new ChartConfiguration
            {
                XAxis = new DateTimeAxis(),
                Theme = new DarkTheme(),
                Title = "Test Chart"
            };

            // Act
            var model = _factory.CreateWithConfiguration(config);

            // Assert
            Assert.NotNull(model);
            Assert.IsType<DateTimeAxis>(model.XAxis);
            Assert.IsType<DarkTheme>(model.Theme);
            Assert.Equal("Test Chart", model.Title);
        }

        [Fact]
        public void CreateWithConfigurationWithPartialConfigurationAppliesOnlyProvidedSettings()
        {
            // Arrange
            var config = new ChartConfiguration
            {
                Title = "Partial Config"
            };

            // Act
            var model = _factory.CreateWithConfiguration(config);

            // Assert
            Assert.NotNull(model);
            Assert.Equal("Partial Config", model.Title);
            Assert.IsType<NumericAxis>(model.XAxis); // Default should remain
            Assert.IsType<LightTheme>(model.Theme); // Default should remain
        }

        [Fact]
        public void CreateWithConfigurationWithEmptyTitleDoesNotOverrideDefault()
        {
            // Arrange
            var config = new ChartConfiguration
            {
                Title = string.Empty
            };

            // Act
            var model = _factory.CreateWithConfiguration(config);

            // Assert
            Assert.NotNull(model);
            Assert.Equal("Chart", model.Title); // Should remain default
        }
    }
}