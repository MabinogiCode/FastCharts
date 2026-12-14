using System;
using System.Globalization;
using System.Threading;
using FastCharts.Core.DataBinding;
using Xunit;

namespace FastCharts.Core.Tests.DataBinding
{
    public class DataBindingConverterTests
    {
        [Fact]
        public void ToDoubleShouldConvertDateTimeToOleAutomationDate()
        {
            var value = new DateTime(2024, 6, 15, 12, 0, 0);

            Assert.Equal(value.ToOADate(), DataBindingConverter.ToDouble(value));
        }

        [Fact]
        public void ToDoubleShouldParseStringsWithInvariantCulture()
        {
            var previous = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("fr-FR");

                Assert.Equal(1.5, DataBindingConverter.ToDouble("1.5"));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
        }
    }
}
