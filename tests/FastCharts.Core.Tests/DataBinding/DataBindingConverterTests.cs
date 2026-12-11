using System;
using System.Globalization;
using System.Threading;
using FastCharts.Core.DataBinding;
using FluentAssertions;
using Xunit;

namespace FastCharts.Core.Tests.DataBinding
{
    public class DataBindingConverterTests
    {
        [Fact]
        public void ToDoubleShouldConvertDateTimeToOleAutomationDate()
        {
            var value = new DateTime(2024, 6, 15, 12, 0, 0);

            DataBindingConverter.ToDouble(value).Should().Be(value.ToOADate());
        }

        [Fact]
        public void ToDoubleShouldParseStringsWithInvariantCulture()
        {
            var previous = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("fr-FR");

                DataBindingConverter.ToDouble("1.5").Should().Be(1.5);
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
        }
    }
}
