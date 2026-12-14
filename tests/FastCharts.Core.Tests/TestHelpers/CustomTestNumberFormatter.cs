using FastCharts.Core.Formatting;

namespace FastCharts.Core.Tests.TestHelpers;

internal sealed class CustomTestNumberFormatter : INumberFormatter
{
    public int CallCount { get; private set; }

    public string Format(double value)
    {
        CallCount++;
        return $"FMT:{value:G2}";
    }
}
