using System.Globalization;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Axes.Ticks;
using FastCharts.Core.Formatting;
using FastCharts.Core.Primitives;
using FastCharts.Core.Scales;

namespace FastCharts.Core.Axes;

/// <summary>
/// Linear numeric axis with "nice" ticks.
/// </summary>
public sealed class NumericAxis : AxisBase, IAxis<double>
{
    private INumberFormatter? _numberFormatter;

    /// <summary>
    /// Initializes a new instance of the <see cref="NumericAxis"/> class.
    /// </summary>
    public NumericAxis()
    {
        Scale = new LinearScale(0, 1, 0, 1);
        Ticker = new NiceTicker();
        DataRange = new FRange(0, 1);
        VisibleRange = new FRange(0, 1);
        _numberFormatter = new CompactNumberFormatter();
    }

    /// <inheritdoc />
    public IScale<double> Scale { get; private set; }

    /// <inheritdoc />
    public ITicker<double> Ticker { get; }

    /// <summary>
    /// Gets or sets the formatter of tick labels, or <c>null</c> to use <see cref="AxisBase.LabelFormat"/>.
    /// </summary>
    public INumberFormatter? NumberFormatter
    {
        get => _numberFormatter;
        set
        {
            if (ReferenceEquals(_numberFormatter, value))
            {
                return;
            }

            _numberFormatter = value;
            NotifyChanged();
        }
    }

    /// <inheritdoc />
    public override void UpdateScale(double pixelMin, double pixelMax)
    {
        if (IsInverted)
        {
            (pixelMin, pixelMax) = (pixelMax, pixelMin);
        }

        Scale = new LinearScale(VisibleRange.Min, VisibleRange.Max, pixelMin, pixelMax);
    }

    /// <inheritdoc />
    public override string? FormatValue(double value, FRange visibleRange)
    {
        if (_numberFormatter is CompactNumberFormatter compact)
        {
            return compact.Format(value, visibleRange.Size);
        }

        return _numberFormatter != null
            ? _numberFormatter.Format(value)
            : value.ToString(LabelFormat ?? "G", CultureInfo.InvariantCulture);
    }
}
