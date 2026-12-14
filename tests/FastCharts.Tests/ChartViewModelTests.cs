using System;
using System.Windows.Input;
using FastCharts.Core;
using FastCharts.Core.Series;
using FastCharts.Core.Primitives;
using FastCharts.Wpf.ViewModels;
using Xunit;

namespace FastCharts.Tests
{
    /// <summary>
    /// Tests pour ChartViewModel
    /// </summary>
    public class ChartViewModelTests
    {
        [Fact]
        public void ConstructorWithNullModelThrowsArgumentNullException()
        {
            // Act & Assert
            Action act = () => new ChartViewModel(null!);
            Assert.Throws<ArgumentNullException>(act);
        }

        [Fact]
        public void ConstructorWithValidModelInitializesCorrectly()
        {
            // Arrange
            var model = new ChartModel();

            // Act
            var viewModel = new ChartViewModel(model);

            // Assert
            Assert.Equal(model, viewModel.Model);
            Assert.False(viewModel.IsInitialized);
            Assert.NotNull(viewModel.InitializeCommand);
            Assert.NotNull(viewModel.AutoFitCommand);
        }

        [Fact]
        public void InitializeFirstTimeConfiguresBehaviorsAndSetsFlag()
        {
            // Arrange
            var model = new ChartModel();
            var viewModel = new ChartViewModel(model);

            // Act
            viewModel.InitializeCommand.Execute(null);

            // Assert
            Assert.True(viewModel.IsInitialized);
            Assert.Equal(7, model.Behaviors.Count); // All default behaviors
        }

        [Fact]
        public void InitializeSecondTimeDoesNotReconfigureBehaviors()
        {
            // Arrange
            var model = new ChartModel();
            var viewModel = new ChartViewModel(model);

            // Act
            viewModel.InitializeCommand.Execute(null);
            var behaviorCountAfterFirst = model.Behaviors.Count;
            viewModel.InitializeCommand.Execute(null);

            // Assert
            Assert.Equal(behaviorCountAfterFirst, model.Behaviors.Count); // Should not change
        }

        [Fact]
        public void AutoFitCommandExecutesModelAutoFit()
        {
            // Arrange
            var model = new ChartModel();
            // Capture original range BEFORE adding series (AddSeries triggers auto-fit internally)
            var originalXRange = model.XAxis.DataRange;
            model.AddSeries(new LineSeries(new[]
            {
                new PointD(0, 0),
                new PointD(10, 20)
            }));
            var viewModel = new ChartViewModel(model);

            // Act
            viewModel.AutoFitCommand.Execute(null);

            // Assert
            Assert.NotEqual(originalXRange, model.XAxis.DataRange); // Range should change from initial default
            Assert.Equal(0, model.XAxis.DataRange.Min);
            Assert.Equal(10, model.XAxis.DataRange.Max);
        }

        [Fact]
        public void ModelPropertyChangedRaisesNotification()
        {
            // Arrange
            var originalModel = new ChartModel();
            var newModel = new ChartModel { Title = "New Chart" };
            var viewModel = new ChartViewModel(originalModel);

            var propertyChanged = false;
            viewModel.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(ChartViewModel.Model))
                {
                    propertyChanged = true;
                }
            };

            // Act
            viewModel.Model = newModel;

            // Assert
            Assert.True(propertyChanged);
            Assert.Equal(newModel, viewModel.Model);
            Assert.False(viewModel.IsInitialized);
        }

        [Fact]
        public void ReplacingModelResetsIsInitializedAndRejectsNull()
        {
            using var first = new ChartModel();
            using var second = new ChartModel();
            var viewModel = new ChartViewModel(first);
            viewModel.InitializeCommand.Execute(null);
            Assert.True(viewModel.IsInitialized);

            viewModel.Model = second;
            Assert.False(viewModel.IsInitialized);
            Assert.Throws<ArgumentNullException>(() => viewModel.Model = null!);
        }
    }
}