using System.Collections.Generic;
using FastCharts.Core.Primitives;
using System.Linq;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Utilities;

namespace FastCharts.Core.Series;

/// <summary>
/// Candlestick / OHLC series with optional volume bars.
/// </summary>
public sealed class OhlcSeries : SeriesBase, ISeriesRangeProvider
{
    /// <summary>
    /// Gets the candles.
    /// </summary>
    public IList<OhlcPoint> Data { get; }
    /// <summary>
    /// Gets or sets the candle width in X units, or <c>null</c> for an automatic width.
    /// </summary>
    public double? Width { get; set; }

    /// <summary>
    /// Body/wick color for rising candles (Close >= Open). Null = theme default.
    /// </summary>
    public ColorRgba? BullColor { get; set; }

    /// <summary>
    /// Body/wick color for falling candles (Close &lt; Open). Null = theme default.
    /// </summary>
    public ColorRgba? BearColor { get; set; }

    /// <summary>
    /// When true, volume bars are drawn in a band at the bottom of the plot
    /// (classic trading layout) using each point's Volume value.
    /// </summary>
    public bool ShowVolume { get; set; }

    /// <summary>
    /// Fraction of the plot height reserved for volume bars (0.05 to 0.5, default 0.2).
    /// </summary>
    public double VolumePaneRatio { get; set; } = 0.2;

    /// <summary>
    /// Opacity of volume bars [0..1] (default 0.35).
    /// </summary>
    public double VolumeOpacity { get; set; } = 0.35;
    /// <summary>
    /// Gets or sets the thickness of the high-low wick (default 1).
    /// </summary>
    public double WickThickness { get; set; } = 1.0;
    /// <summary>
    /// Gets or sets the body opacity of rising candles, 0 to 1 (default 0.9).
    /// </summary>
    public double UpFillOpacity { get; set; } = 0.9;
    /// <summary>
    /// Gets or sets the body opacity of falling candles, 0 to 1 (default 0.4).
    /// </summary>
    public double DownFillOpacity { get; set; } = 0.4;
    /// <summary>
    /// Gets or sets whether candle bodies are filled (default <c>true</c>).
    /// </summary>
    public bool Filled { get; set; } = true;
    /// <inheritdoc />
    public override bool IsEmpty => Data == null || Data.Count == 0;

    /// <summary>
    /// Initializes a new, empty <see cref="OhlcSeries"/>.
    /// </summary>
    public OhlcSeries() => Data = new List<OhlcPoint>();
    /// <summary>
    /// Initializes a new <see cref="OhlcSeries"/> with the given candles.
    /// </summary>
    public OhlcSeries(IEnumerable<OhlcPoint> points) => Data = new List<OhlcPoint>(points);

    /// <summary>
    /// Returns the candle width: <see cref="Width"/> when set, otherwise a width derived from the X spacing.
    /// </summary>
    public double GetWidthFor(int _)
    {
        if (Width.HasValue)
        {
            return Width.Value;
        }
        if (Data.Count >= 2)
        {
            var minDx = double.PositiveInfinity;
            for (var i = 1; i < Data.Count; i++)
            {
                var dx = System.Math.Abs(Data[i].X - Data[i - 1].X);
                if (dx > 0 && dx < minDx)
                {
                    minDx = dx;
                }
            }
            if (double.IsInfinity(minDx) || minDx <= 0)
            {
                return 1.0;
            }
            return minDx * 0.6;
        }
        return 1.0;
    }

    /// <summary>
    /// Gets the X extent of the candles, including half a candle width on each side.
    /// </summary>
    public FRange GetXRange()
    {
        lock (SyncRoot)
        {
            if (IsEmpty)
            {
                return new FRange(0, 0);
            }

            var (minX, maxX) = DataHelper.GetMinMax(Data, p => p.X);
            var half = GetWidthFor(0) * 0.5;
            return new FRange(minX - half, maxX + half);
        }
    }

    /// <summary>
    /// Gets the Y extent from the lowest low to the highest high.
    /// </summary>
    public FRange GetYRange()
    {
        lock (SyncRoot)
        {
            if (IsEmpty)
            {
                return new FRange(0, 0);
            }

            var (minY, maxY) = DataHelper.GetMinMax(Data, p => p.Low, p => p.High);
            return new FRange(minY, maxY);
        }
    }

    bool ISeriesRangeProvider.TryGetRanges(out FRange xRange, out FRange yRange)
    {
        lock (SyncRoot)
        {
            if (IsEmpty)
            {
                xRange = default;
                yRange = default;
                return false;
            }

            xRange = GetXRange();
            yRange = GetYRange();
            return true;
        }
    }
}
