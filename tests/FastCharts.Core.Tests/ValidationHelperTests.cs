using System;
using System.Linq;
using FastCharts.Core.Helpers;
using FastCharts.Core.Primitives;
using Xunit;

namespace FastCharts.Core.Tests
{
    /// <summary>
    /// ? SOLID PRINCIPLES: Comprehensive unit tests for ValidationHelper
    /// Ensures all validation logic is properly tested and maintainable
    /// </summary>
    public class ValidationHelperTests
    {
        [Theory]
        [InlineData(0.0, true)]
        [InlineData(1.0, true)]
        [InlineData(-1.0, true)]
        [InlineData(double.MaxValue, true)]
        [InlineData(double.MinValue, true)]
        [InlineData(double.NaN, false)]
        [InlineData(double.PositiveInfinity, false)]
        [InlineData(double.NegativeInfinity, false)]
        public void IsFiniteValidatesDoubleValuesCorrectly(double value, bool expected)
        {
            // Act
            var result = ValidationHelper.IsFinite(value);

            // Assert
            Assert.Equal(expected, result);
        }

        [Theory]
        [InlineData(0.0, 1.0, true)]
        [InlineData(-10.0, 10.0, true)]
        [InlineData(1.0, 1.0, false)] // Min equals Max
        [InlineData(1.0, 0.0, false)] // Min greater than Max
        [InlineData(double.NaN, 1.0, false)]
        [InlineData(0.0, double.NaN, false)]
        [InlineData(double.PositiveInfinity, 1.0, false)]
        [InlineData(0.0, double.PositiveInfinity, false)]
        public void IsValidRangeWithMinMaxValidatesCorrectly(double min, double max, bool expected)
        {
            // Act
            var result = ValidationHelper.IsValidRange(min, max);

            // Assert
            Assert.Equal(expected, result);
        }

        [Fact]
        public void IsValidRangeWithFRangeValidatesCorrectly()
        {
            // Arrange & Act & Assert
            Assert.True(ValidationHelper.IsValidRange(new FRange(0, 10)));
            Assert.True(ValidationHelper.IsValidRange(new FRange(-5, 5)));
            Assert.False(ValidationHelper.IsValidRange(new FRange(10, 10))); // Equal values
            Assert.False(ValidationHelper.IsValidRange(new FRange(10, 5))); // Inverted
        }

        [Theory]
        [InlineData(0.0, 0.0, true)]
        [InlineData(1.5, -2.3, true)]
        [InlineData(double.MaxValue, double.MinValue, true)]
        [InlineData(double.NaN, 1.0, false)]
        [InlineData(1.0, double.NaN, false)]
        [InlineData(double.NaN, double.NaN, false)]
        [InlineData(double.PositiveInfinity, 1.0, false)]
        [InlineData(1.0, double.NegativeInfinity, false)]
        public void AreValidCoordinatesValidatesCoordinatePairsCorrectly(double x, double y, bool expected)
        {
            // Act
            var result = ValidationHelper.AreValidCoordinates(x, y);

            // Assert
            Assert.Equal(expected, result);
        }

        [Theory]
        [InlineData(1.0, true)]
        [InlineData(0.5, true)]
        [InlineData(2.0, true)]
        [InlineData(0.1, true)]
        [InlineData(100.0, true)]
        [InlineData(0.0, false)] // Zero is not valid for zoom
        [InlineData(-1.0, false)] // Negative is not valid for zoom
        [InlineData(double.NaN, false)]
        [InlineData(double.PositiveInfinity, false)]
        [InlineData(double.NegativeInfinity, false)]
        public void IsValidZoomFactorValidatesZoomFactorsCorrectly(double factor, bool expected)
        {
            // Act
            var result = ValidationHelper.IsValidZoomFactor(factor);

            // Assert
            Assert.Equal(expected, result);
        }

        [Fact]
        public void ValidationHelperIsStaticClassAndCannotBeInstantiated()
        {
            // ? SIMPLIFIED APPROACH: Just verify we can use static members
            // If the class is truly static, these calls should work
            var isFinite = ValidationHelper.IsFinite(42.0);
            var isValidRange = ValidationHelper.IsValidRange(0.0, 100.0);
            var areValidCoords = ValidationHelper.AreValidCoordinates(10.0, 20.0);
            var isValidZoom = ValidationHelper.IsValidZoomFactor(1.5);

            // Assert basic functionality works
            Assert.True(isFinite);
            Assert.True(isValidRange);
            Assert.True(areValidCoords);
            Assert.True(isValidZoom);

            // ? ALTERNATIVE: Test that type has static characteristics
            var type = typeof(ValidationHelper);

            // A static class should have no public constructors
            var publicConstructors = type.GetConstructors(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            Assert.Empty(publicConstructors);

            // All public methods should be static
            var publicMethods = type.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            var methodsFromObject = publicMethods.Where(m => m.DeclaringType == typeof(object)).Count();
            var totalMethods = publicMethods.Length;

            // Static classes only have methods inherited from Object (GetType, ToString, etc.)
            Assert.Equal(methodsFromObject, totalMethods);
        }

        [Fact]
        public void IsValidRangeWithEdgeCasesHandlesCorrectly()
        {
            // Arrange & Act & Assert

            // Very small differences
            Assert.True(ValidationHelper.IsValidRange(0.0, double.Epsilon));

            // Very large ranges
            Assert.True(ValidationHelper.IsValidRange(double.MinValue / 2, double.MaxValue / 2));

            // Mixed finite/infinite values
            Assert.False(ValidationHelper.IsValidRange(0.0, double.PositiveInfinity));
            Assert.False(ValidationHelper.IsValidRange(double.NegativeInfinity, 0.0));
        }

        [Fact]
        public void AreValidCoordinatesWithEdgeCasesHandlesCorrectly()
        {
            // Arrange & Act & Assert

            // Very small values
            Assert.True(ValidationHelper.AreValidCoordinates(double.Epsilon, -double.Epsilon));

            // Very large values
            Assert.True(ValidationHelper.AreValidCoordinates(double.MaxValue / 2, double.MinValue / 2));

            // Edge precision values
            Assert.True(ValidationHelper.AreValidCoordinates(1e-300, 1e300));
        }
    }
}