using System.Collections.Generic;
using System.Linq;
using FastCharts.Core.Primitives;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Utilities;

namespace FastCharts.Core.Series;

/// <summary>
/// Error bar series around a central Y value at X, with symmetric or asymmetric errors.
/// </summary>
public sealed class ErrorBarSeries : SeriesBase, ISeriesRangeProvider
{
    /// <summary>
    /// Gets the error bar points.
    /// </summary>
    public IList<ErrorBarPoint> Data { get; }
    /// <summary>
    /// Gets or sets the width of the end caps in X units, or <c>null</c> for an automatic width.
    /// </summary>
    public double? CapWidth { get; set; }
    /// <inheritdoc />
    public override bool IsEmpty => Data == null || Data.Count == 0;

    /// <summary>
    /// Initializes a new, empty <see cref="ErrorBarSeries"/>.
    /// </summary>
    public ErrorBarSeries()
    {
        Data = new List<ErrorBarPoint>();
        StrokeThickness = 1.2;
    }

    /// <summary>
    /// Initializes a new <see cref="ErrorBarSeries"/> with the given points.
    /// </summary>
    public ErrorBarSeries(IEnumerable<ErrorBarPoint> points)
    {
        Data = new List<ErrorBarPoint>(points);
        StrokeThickness = 1.2;
    }

    /// <summary>
    /// Returns the cap width: <see cref="CapWidth"/> when set, otherwise a quarter of the smallest X spacing.
    /// </summary>
    public double GetCapWidth()
    {
        if (CapWidth.HasValue)
        {
            return CapWidth.Value;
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
            return minDx * 0.25;
        }
        return 1.0;
    }

    /// <summary>
    /// Gets the X extent of the points, including half a cap width on each side.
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
            var half = GetCapWidth() * 0.5;
            return new FRange(minX - half, maxX + half);
        }
    }

    /// <summary>
    /// Gets the Y extent of the points including their error bars.
    /// </summary>
    public FRange GetYRange()
    {
        lock (SyncRoot)
        {
            if (IsEmpty)
            {
                return new FRange(0, 0);
            }

            var (minY, maxY) = DataHelper.GetMinMax(
                Data,
                p => p.Y - (p.NegativeError ?? p.PositiveError),
                p => p.Y + p.PositiveError);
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
