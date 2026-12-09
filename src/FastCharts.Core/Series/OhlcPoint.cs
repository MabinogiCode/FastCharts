namespace FastCharts.Core.Series;

/// <summary>
/// One candle: open, high, low, close at an X position, with optional volume.
/// </summary>
public struct OhlcPoint
{
    /// <summary>
    /// Gets or sets the X coordinate of the candle.
    /// </summary>
    public double X { get; set; }
    /// <summary>
    /// Gets or sets the opening value.
    /// </summary>
    public double Open { get; set; }
    /// <summary>
    /// Gets or sets the highest value.
    /// </summary>
    public double High { get; set; }
    /// <summary>
    /// Gets or sets the lowest value.
    /// </summary>
    public double Low { get; set; }
    /// <summary>
    /// Gets or sets the closing value.
    /// </summary>
    public double Close { get; set; }

    /// <summary>
    /// Optional traded volume for this period (rendered when OhlcSeries.ShowVolume is true).
    /// </summary>
    public double? Volume { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="OhlcPoint"/> struct without volume.
    /// </summary>
    public OhlcPoint(double x, double open, double high, double low, double close)
    {
        X = x;
        Open = open;
        High = high;
        Low = low;
        Close = close;
        Volume = null;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="OhlcPoint"/> struct with a volume.
    /// </summary>
    public OhlcPoint(double x, double open, double high, double low, double close, double volume)
    {
        X = x;
        Open = open;
        High = high;
        Low = low;
        Close = close;
        Volume = volume;
    }
}
