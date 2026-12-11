using System;
using FastCharts.Core.Formatting;

namespace FastCharts.Core.Tests
{
    /// <summary>
    /// Number formatter that runs a callback while the renderer is drawing axis labels.
    /// </summary>
    public sealed class ReentrantNumberFormatter : INumberFormatter
    {
        private readonly Action _onFormat;

        public ReentrantNumberFormatter(Action onFormat)
        {
            _onFormat = onFormat;
        }

        public string Format(double value)
        {
            _onFormat();
            return "x";
        }
    }
}
