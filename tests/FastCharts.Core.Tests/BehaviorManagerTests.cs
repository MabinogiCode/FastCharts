using System.Collections.Generic;
using FastCharts.Core.Services;
using FastCharts.Core.Interaction;
using FastCharts.Core.Interaction.Behaviors;
using Xunit;

namespace FastCharts.Core.Tests
{
    /// <summary>
    /// Tests for BehaviorManager
    /// </summary>
    public class BehaviorManagerTests
    {
        private readonly BehaviorManager _behaviorManager;

        public BehaviorManagerTests()
        {
            _behaviorManager = new BehaviorManager();
        }

        [Fact]
        public void ConfigureDefaultBehaviorsWithEmptyListAddsAllDefaultBehaviors()
        {
            // Arrange
            var behaviors = new List<IBehavior>();

            // Act
            _behaviorManager.ConfigureDefaultBehaviors(behaviors);

            // Assert
            Assert.Equal(7, behaviors.Count);
            Assert.Single(behaviors, b => b is CrosshairBehavior);
            Assert.Single(behaviors, b => b is MultiSeriesTooltipBehavior);
            Assert.Single(behaviors, b => b is ZoomRectBehavior);
            Assert.Single(behaviors, b => b is NearestPointBehavior);
            Assert.Single(behaviors, b => b is LegendToggleBehavior);
            Assert.Single(behaviors, b => b is ZoomWheelBehavior);
            Assert.Single(behaviors, b => b is PanBehavior);
        }

        [Fact]
        public void ConfigureDefaultBehaviorsWithNonEmptyListDoesNotAddBehaviors()
        {
            // Arrange
            var behaviors = new List<IBehavior> { new CrosshairBehavior() };

            // Act
            _behaviorManager.ConfigureDefaultBehaviors(behaviors);

            // Assert
            Assert.Single(behaviors); // Should remain unchanged
        }

        [Fact]
        public void EnsureBehaviorTypeWithoutExistingTypeAddsBehavior()
        {
            // Arrange
            var behaviors = new List<IBehavior>();

            // Act
            _behaviorManager.EnsureBehaviorType<CrosshairBehavior>(behaviors);

            // Assert
            Assert.Single(behaviors);
            Assert.Single(behaviors, b => b is CrosshairBehavior);
        }

        [Fact]
        public void EnsureBehaviorTypeWithExistingTypeDoesNotAddDuplicate()
        {
            // Arrange
            var behaviors = new List<IBehavior> { new CrosshairBehavior() };

            // Act
            _behaviorManager.EnsureBehaviorType<CrosshairBehavior>(behaviors);

            // Assert
            Assert.Single(behaviors); // Should not duplicate
        }

        [Fact]
        public void RemoveBehaviorTypeWithExistingTypeRemovesBehavior()
        {
            // Arrange
            var behaviors = new List<IBehavior>
            {
                new CrosshairBehavior(),
                new ZoomWheelBehavior(),
                new CrosshairBehavior() // Duplicate to test removal of all instances
            };

            // Act
            _behaviorManager.RemoveBehaviorType<CrosshairBehavior>(behaviors);

            // Assert
            Assert.Single(behaviors);
            Assert.DoesNotContain(behaviors, b => b is CrosshairBehavior);
            Assert.Single(behaviors, b => b is ZoomWheelBehavior);
        }

        [Fact]
        public void RemoveBehaviorTypeWithoutExistingTypeDoesNothing()
        {
            // Arrange
            var behaviors = new List<IBehavior> { new ZoomWheelBehavior() };

            // Act
            _behaviorManager.RemoveBehaviorType<CrosshairBehavior>(behaviors);

            // Assert
            Assert.Single(behaviors);
            Assert.Single(behaviors, b => b is ZoomWheelBehavior);
        }
    }
}