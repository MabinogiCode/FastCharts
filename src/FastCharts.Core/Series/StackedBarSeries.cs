using System.Collections.Generic;
using System.Linq;
using FastCharts.Core.Primitives;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Utilities;

namespace FastCharts.Core.Series;

/// <summary>
/// Stacked bar series: each X holds several segment values stacked on top of each other.
/// </summary>
public sealed class StackedBarSeries : SeriesBase, ISeriesRangeProvider
{
    /// <summary>
    /// Gets the stacks.
    /// </summary>
    public IList<StackedBarPoint> Data { get; }
    /// <summary>
    /// Gets or sets the width of every stack in X units, or <c>null</c> for per-point or automatic widths.
    /// </summary>
    public double? Width { get; set; }
    /// <summary>
    /// Gets or sets the Y value stacks start from (default 0).
    /// </summary>
    public double Baseline { get; set; }
    /// <summary>
    /// Gets or sets the fill opacity, 0 to 1 (default 0.85).
    /// </summary>
    public double FillOpacity { get; set; } = 0.85;
    /// <summary>
    /// Gets or sets the number of series sharing each X slot when stacks are drawn side by side (default 1).
    /// </summary>
    public int? GroupCount { get; set; }
    /// <summary>
    /// Gets or sets the position of this series within its group, from 0 to <see cref="GroupCount"/> - 1.
    /// </summary>
    public int? GroupIndex { get; set; }
    /// <inheritdoc />
    public override bool IsEmpty => Data == null || Data.Count == 0;
    /// <summary>
    /// Initializes a new, empty <see cref="StackedBarSeries"/>.
    /// </summary>
    public StackedBarSeries()
    {
        Data = new List<StackedBarPoint>();
        Baseline = 0.0;
    }
    /// <summary>
    /// Initializes a new <see cref="StackedBarSeries"/> with the given stacks.
    /// </summary>
    public StackedBarSeries(IEnumerable<StackedBarPoint> points)
    {
        Data = new List<StackedBarPoint>(points);
        Baseline = 0.0;
    }
    /// <summary>
    /// Returns the width of the stack at the given index: the series width, else the point width, else an automatic width.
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
    /// Gets the X extent of the stacks, including half a stack width on each side.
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
    /// Gets the Y extent from the lowest negative total to the highest positive total, including the baseline.
    /// </summary>
    public FRange GetYRange()
    {
        lock (SyncRoot)
        {
            if (IsEmpty)
            {
                return new FRange(0, 0);
            }

            double CalculateBottom(StackedBarPoint p)
            {
                var neg = 0.0;
                if (p.Values != null)
                {
                    for (var i = 0; i < p.Values.Length; i++)
                    {
                        var v = p.Values[i];
                        if (!double.IsNaN(v) && !double.IsInfinity(v) && v < 0)
                        {
                            neg += v;
                        }
                    }
                }

                return System.Math.Min(Baseline, Baseline + neg);
            }

            double CalculateTop(StackedBarPoint p)
            {
                var pos = 0.0;
                if (p.Values != null)
                {
                    for (var i = 0; i < p.Values.Length; i++)
                    {
                        var v = p.Values[i];
                        if (!double.IsNaN(v) && !double.IsInfinity(v) && v >= 0)
                        {
                            pos += v;
                        }
                    }
                }

                return System.Math.Max(Baseline, Baseline + pos);
            }

            var (minY, maxY) = DataHelper.GetMinMax(Data, CalculateBottom, CalculateTop);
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
