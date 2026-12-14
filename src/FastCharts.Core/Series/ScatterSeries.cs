using System.Collections.Generic;
using System.Linq;
using FastCharts.Core.Primitives;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Utilities;

namespace FastCharts.Core.Series;

/// <summary>
/// Scatter series: one marker per point, no connecting line.
/// </summary>
public class ScatterSeries : SeriesBase, IScatterSeries, ISeriesRangeProvider
{
    /// <summary>
    /// Gets the points.
    /// </summary>
    public IList<PointD> Data { get; }

    /// <inheritdoc />
    IReadOnlyList<PointD> IScatterSeries.Data => (IReadOnlyList<PointD>)Data;
    /// <summary>
    /// Gets or sets the marker size.
    /// </summary>
    public double MarkerSize { get; set; }
    /// <summary>
    /// Gets or sets the marker shape.
    /// </summary>
    public MarkerShape MarkerShape { get; set; }
    /// <inheritdoc />
    public override bool IsEmpty => Data == null || Data.Count == 0;

    /// <summary>
    /// Initializes a new, empty <see cref="ScatterSeries"/>.
    /// </summary>
    public ScatterSeries()
    {
        Data = new List<PointD>();
        MarkerSize = 5.0;
        MarkerShape = MarkerShape.Circle;
    }

    /// <summary>
    /// Initializes a new <see cref="ScatterSeries"/> with the given points.
    /// </summary>
    public ScatterSeries(IEnumerable<PointD> points)
    {
        Data = new List<PointD>(points);
        MarkerSize = 5.0;
        MarkerShape = MarkerShape.Circle;
    }

    /// <summary>
    /// Gets the X extent of the points.
    /// </summary>
    public FRange GetXRange()
    {
        lock (SyncRoot)
        {
            if (IsEmpty)
            {
                return new FRange(0, 0);
            }

            var (min, max) = DataHelper.GetMinMax(Data, p => p.X);
            return new FRange(min, max);
        }
    }

    /// <summary>
    /// Gets the Y extent of the points.
    /// </summary>
    public FRange GetYRange()
    {
        lock (SyncRoot)
        {
            if (IsEmpty)
            {
                return new FRange(0, 0);
            }

            var (min, max) = DataHelper.GetMinMax(Data, p => p.Y);
            return new FRange(min, max);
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
