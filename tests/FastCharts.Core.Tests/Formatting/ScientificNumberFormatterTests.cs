using FastCharts.Core.Formatting;
using System;
using Xunit;

namespace FastCharts.Core.Tests.Formatting
{
    /// <summary>
    /// Tests for ScientificNumberFormatter
    /// </summary>
    public class ScientificNumberFormatterTests
    {
        [Fact]
        public void ScientificNumberFormatterPowersOf10FormatsNicely()
        {
            // Arrange
            var formatter = new ScientificNumberFormatter();

            // Act & Assert
            Assert.Equal("1", formatter.Format(1));
            Assert.Equal("10^1", formatter.Format(10));
            Assert.Equal("10^2", formatter.Format(100));
            Assert.Equal("10^3", formatter.Format(1000));
            Assert.Equal("10^-1", formatter.Format(0.1));
            Assert.Equal("10^-2", formatter.Format(0.01));
        }

        [Fact]
        public void ScientificNumberFormatterNonPowersOf10UsesScientificNotation()
        {
            // Arrange
            var formatter = new ScientificNumberFormatter(2);

            // Act & Assert
            // With significantDigits=2, we expect 2 significant digits total in mantissa: X.Y format
            Assert.Equal("2.5E+00", formatter.Format(2.5));
            Assert.Equal("1.2E+02", formatter.Format(123.456));  // Rounded to 2 significant digits
            Assert.Equal("1.2E-03", formatter.Format(0.00123));  // Rounded to 2 significant digits
        }

        [Fact]
        public void ScientificNumberFormatterSpecialValuesHandlesCorrectly()
        {
            // Arrange
            var formatter = new ScientificNumberFormatter();

            // Act & Assert
            Assert.Equal("0", formatter.Format(0));
            Assert.Equal("NaN", formatter.Format(double.NaN));
            Assert.Equal("∞", formatter.Format(double.PositiveInfinity));
            Assert.Equal("-∞", formatter.Format(double.NegativeInfinity));
        }

        [Fact]
        public void ScientificNumberFormatterMultiplesOfPowersOf10FormatsNicely()
        {
            // Arrange
            var formatter = new ScientificNumberFormatter();

            // Act & Assert
            Assert.Equal("2×10^3", formatter.Format(2000));
            Assert.Equal("5×10^6", formatter.Format(5000000));
            Assert.Equal("3×10^-3", formatter.Format(0.003));
        }
    }
}