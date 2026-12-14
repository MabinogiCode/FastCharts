using System.Collections.Generic;
using System.Linq;
using FastCharts.Core.Primitives;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Utilities;

namespace FastCharts.Core.Series;

/// <summary>
/// Vertical bar series drawn from a baseline; bars can be grouped side by side with <see cref="GroupCount"/> and <see cref="GroupIndex"/>.
/// </summary>
public class BarSeries : SeriesBase, IBarSeries, ISeriesRangeProvider
{
    /// <summary>
    /// Gets the bars.
    /// </summary>
    public IList<BarPoint> Data { get; }

    /// <inheritdoc />
    IReadOnlyList<BarPoint> IBarSeries.Data => (IReadOnlyList<BarPoint>)Data;
    /// <summary>
    /// Gets or sets the width of every bar in X units, or <c>null</c> to use per-point or automatic widths.
    /// </summary>
    public double? Width { get; set; }
    /// <summary>
    /// Gets or sets the Y value bars start from (default 0).
    /// </summary>
    public double Baseline { get; set; }
    /// <summary>
    /// Gets or sets the fill opacity, 0 to 1 (default 0.85).
    /// </summary>
    public double FillOpacity { get; set; }
    /// <summary>
    /// Gets or sets the number of series sharing each X slot when bars are drawn side by side (default 1).
    /// </summary>
    public int? GroupCount { get; set; }
    /// <summary>
    /// Gets or sets the position of this series within its group, from 0 to <see cref="GroupCount"/> - 1.
    /// </summary>
    public int? GroupIndex { get; set; }
    /// <inheritdoc />
    public override bool IsEmpty => Data == null || Data.Count == 0;

    /// <summary>
    /// Initializes a new, empty <see cref="BarSeries"/>.
    /// </summary>
    public BarSeries()
    {
        Data = new List<BarPoint>();
        Baseline = 0.0;
        FillOpacity = 0.85;
    }

    /// <summary>
    /// Initializes a new <see cref="BarSeries"/> with the given bars.
    /// </summary>
    public BarSeries(IEnumerable<BarPoint> points)
    {
        Data = new List<BarPoint>(points);
        Baseline = 0.0;
        FillOpacity = 0.85;
    }

    /// <summary>
    /// Returns the width of the bar at the given index: the series width, else the point width, else <see cref="GetAutoWidth"/>.
    /// </summary>
    public double GetWidthFor(int index)
    {
        if (Width.HasValue)
        {
            return Width.Value;
        }
        if (index >= 0 && index < Data.Count)
        {
            var w = Data[index].Width;
            if (w.HasValue && w.Value > 0)
            {
                return w.Value;
            }
        }
        return GetAutoWidth();
    }

    /// <summary>
    /// Default bar width used when neither <see cref="Width"/> nor the point's own width is set:
    /// 80% of the smallest X spacing. O(n) — renderers compute it once per frame, not per bar.
    /// </summary>
    public double GetAutoWidth()
    {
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
            return minDx * 0.8;
        }
        return 1.0;
    }

    /// <summary>
    /// Gets the X extent of the bars, including half a bar width on each side.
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
            var w0 = GetWidthFor(0) * 0.5;
            var wN = GetWidthFor(Data.Count - 1) * 0.5;
            return new FRange(minX - w0, maxX + wN);
        }
    }

    /// <summary>
    /// Gets the Y extent of the bars, including the baseline.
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
                p => System.Math.Min(p.Y, Baseline),
                p => System.Math.Max(p.Y, Baseline));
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
