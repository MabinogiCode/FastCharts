using System.Collections.Generic;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Primitives;
using FastCharts.Core.Utilities;

namespace FastCharts.Core.Series;

/// <summary>
/// Filled band between a lower and an upper curve (e.g. Bollinger bands, confidence intervals).
/// </summary>
public sealed class BandSeries : SeriesBase, ISeriesRangeProvider
{
    /// <summary>
    /// Gets the band points.
    /// </summary>
    public IList<BandPoint> Data { get; }

    /// <summary>
    /// Gets or sets the fill opacity, 0 to 1 (default 0.25).
    /// </summary>
    public double FillOpacity { get; set; }

    /// <inheritdoc />
    public override bool IsEmpty => Data == null || Data.Count == 0;

    /// <summary>
    /// Initializes a new, empty <see cref="BandSeries"/>.
    /// </summary>
    public BandSeries()
    {
        Data = new List<BandPoint>();
        FillOpacity = 0.25;
    }

    /// <summary>
    /// Initializes a new <see cref="BandSeries"/> with the given points.
    /// </summary>
    public BandSeries(IEnumerable<BandPoint> points)
    {
        Data = new List<BandPoint>(points);
        FillOpacity = 0.25;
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

            var (minX, maxX) = DataHelper.GetMinMax(Data, p => p.X);
            var (minY, maxY) = DataHelper.GetMinMax(Data, p => p.YLow, p => p.YHigh);
            xRange = new FRange(minX, maxX);
            yRange = new FRange(minY, maxY);
            return true;
        }
    }
}
