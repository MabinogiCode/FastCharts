using System;
using System.Collections.Generic;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Helpers;
using FastCharts.Core.Primitives;
using FastCharts.Core.Resampling;
using FastCharts.Core.Utilities;

namespace FastCharts.Core.Series;

/// <summary>
/// Line series with automatic LTTB resampling for optimal performance.
/// Thread-safety: mutations through the series API and reads by renderers/behaviors are
/// serialized on <see cref="SeriesBase.SyncRoot"/>, so points may be appended from a
/// background thread while the chart renders.
/// </summary>
public class LineSeries : SeriesBase, ILineSeries, ISeriesRangeProvider
{
    private const int SortUnknown = 0;
    private const int SortedByX = 1;
    private const int NotSortedByX = 2;

    private readonly IList<PointD> _data;
    private readonly IReadOnlyList<PointD> _readOnlyData;
    private readonly TrackedPointList _trackedData;
    private IResampler? _resampler;
    private bool _enableAutoResampling = true;
    private int _autoResampleThreshold = 2000;
    private IReadOnlyList<PointD>? _cachedResampledData;
    private int _cacheVersion = -1;
    private int _cacheCount = -1;
    private int _cacheWidth = -1;
    private int _cacheStart = -1;
    private int _cacheEnd = -1;
    private int _lastSourceCount;
    private int _sortState = SortUnknown;
    private bool _showMarkers;
    private double _markerSize = 5.0;
    private MarkerShape _markerShape = MarkerShape.Circle;
    private LineSmoothing _smoothing = LineSmoothing.None;
    private LineStyle _lineStyle = LineStyle.Solid;

    /// <summary>
    /// Raw data points. Direct mutations through this list automatically invalidate
    /// resampling/geometry caches and notify hosting charts; prefer <see cref="AddPoints"/>
    /// or <see cref="ReplacePoints"/> for bulk updates.
    /// </summary>
    public IList<PointD> Data => _trackedData;

    /// <inheritdoc />
    IReadOnlyList<PointD> ILineSeries.Data => _trackedData;

    /// <inheritdoc />
    public override bool IsEmpty => _data.Count == 0;

    /// <summary>
    /// Initializes a new, empty <see cref="LineSeries"/>.
    /// </summary>
    public LineSeries()
    {
        var list = new List<PointD>();
        _data = list;
        _readOnlyData = list;
        _trackedData = CreateTrackedData(list);
        StrokeThickness = 1.0;
        _resampler = new LttbResampler();
        _sortState = SortedByX;
    }

    /// <summary>
    /// Initializes a new <see cref="LineSeries"/> backed by a custom list implementation (e.g., circular buffer).
    /// </summary>
    internal LineSeries(IList<PointD> backingList, IReadOnlyList<PointD> readOnlyView)
    {
        _data = backingList ?? throw new ArgumentNullException(nameof(backingList));
        _readOnlyData = readOnlyView ?? throw new ArgumentNullException(nameof(readOnlyView));
        _trackedData = CreateTrackedData(_data);
        StrokeThickness = 1.0;
        _resampler = new LttbResampler();
        _sortState = _data.Count == 0 ? SortedByX : SortUnknown;
    }

    /// <summary>
    /// Initializes a new <see cref="LineSeries"/> with the given points.
    /// </summary>
    public LineSeries(IEnumerable<PointD> points)
    {
        var list = new List<PointD>(points);
        _data = list;
        _readOnlyData = list;
        _trackedData = CreateTrackedData(list);
        StrokeThickness = 1.0;
        _resampler = new LttbResampler();
    }

    /// <summary>
    /// Creates a line series from X/Y pairs — e.g. a <c>Dictionary&lt;double, double&gt;</c>.
    /// Points are sorted by X so the curve renders correctly regardless of source ordering.
    /// </summary>
    public LineSeries(IEnumerable<KeyValuePair<double, double>> points)
    {
        var list = new List<PointD>();
        if (points != null)
        {
            foreach (var pair in points)
            {
                list.Add(new PointD(pair.Key, pair.Value));
            }

            list.Sort((a, b) => a.X.CompareTo(b.X));
        }

        _data = list;
        _readOnlyData = list;
        _trackedData = CreateTrackedData(list);
        StrokeThickness = 1.0;
        _resampler = new LttbResampler();
    }

    /// <summary>
    /// Creates a line series from Y values only; X becomes the 0-based index.
    /// </summary>
    public LineSeries(IEnumerable<double> values)
    {
        var list = new List<PointD>();
        if (values != null)
        {
            var i = 0;
            foreach (var value in values)
            {
                list.Add(new PointD(i++, value));
            }
        }

        _data = list;
        _readOnlyData = list;
        _trackedData = CreateTrackedData(list);
        StrokeThickness = 1.0;
        _resampler = new LttbResampler();
        _sortState = SortedByX;
    }

    private TrackedPointList CreateTrackedData(IList<PointD> backing)
    {
        return new TrackedPointList(
            backing,
            SyncRoot,
            () =>
            {
                _sortState = SortUnknown;
                InvalidateRenderCache();
            },
            NotifyChanged);
    }

    /// <summary>
    /// Direct access to the backing list for derived classes (no copy).
    /// Derived classes mutate it under <see cref="SeriesBase.SyncRoot"/>.
    /// </summary>
    protected IList<PointD> DataCore => _data;

    /// <summary>
    /// Gets or sets whether markers are drawn on data points.
    /// </summary>
    public bool ShowMarkers
    {
        get => _showMarkers;
        set
        {
            if (_showMarkers == value)
            {
                return;
            }

            _showMarkers = value;
            NotifyChanged();
        }
    }

    /// <summary>
    /// Gets or sets the marker size in pixels (when <see cref="ShowMarkers"/> is true).
    /// </summary>
    public double MarkerSize
    {
        get => _markerSize;
        set
        {
            if (DoubleUtils.AreExact(_markerSize, value))
            {
                return;
            }

            _markerSize = value;
            NotifyChanged();
        }
    }

    /// <summary>
    /// Gets or sets the marker shape (when <see cref="ShowMarkers"/> is true).
    /// </summary>
    public MarkerShape MarkerShape
    {
        get => _markerShape;
        set
        {
            if (_markerShape == value)
            {
                return;
            }

            _markerShape = value;
            NotifyChanged();
        }
    }

    /// <summary>
    /// Gets or sets the line interpolation mode.
    /// </summary>
    public LineSmoothing Smoothing
    {
        get => _smoothing;
        set
        {
            if (_smoothing == value)
            {
                return;
            }

            _smoothing = value;
            NotifyChanged();
        }
    }

    /// <summary>
    /// Gets or sets the stroke dash pattern of the line (solid, dashed, dotted, dash-dot).
    /// </summary>
    public LineStyle LineStyle
    {
        get => _lineStyle;
        set
        {
            if (_lineStyle == value)
            {
                return;
            }

            _lineStyle = value;
            NotifyChanged();
        }
    }

    /// <summary>
    /// Gets or sets the resampling algorithm used for large datasets.
    /// </summary>
    public IResampler? Resampler
    {
        get => _resampler;
        set
        {
            lock (SyncRoot)
            {
                _resampler = value;
                InvalidateRenderCache();
            }

            NotifyChanged();
        }
    }

    /// <summary>
    /// Gets or sets whether automatic resampling is enabled.
    /// </summary>
    public bool EnableAutoResampling
    {
        get => _enableAutoResampling;
        set
        {
            lock (SyncRoot)
            {
                _enableAutoResampling = value;
                InvalidateRenderCache();
            }

            NotifyChanged();
        }
    }

    /// <summary>
    /// Gets or sets the point count threshold above which auto-resampling kicks in.
    /// </summary>
    public int AutoResampleThreshold
    {
        get => _autoResampleThreshold;
        set
        {
            lock (SyncRoot)
            {
                _autoResampleThreshold = Math.Max(100, value);
                InvalidateRenderCache();
            }

            NotifyChanged();
        }
    }

    /// <summary>
    /// Gets the effective data for rendering, with resampling applied if needed, over the whole series.
    /// </summary>
    public virtual IReadOnlyList<PointD> GetRenderData(int viewportPixelWidth = 800)
    {
        return GetRenderDataCore(viewportPixelWidth, null);
    }

    /// <summary>
    /// Gets the effective data for rendering the visible X window only.
    /// </summary>
    public virtual IReadOnlyList<PointD> GetRenderData(int viewportPixelWidth, FRange visibleXRange)
    {
        return GetRenderDataCore(viewportPixelWidth, visibleXRange);
    }

    private IReadOnlyList<PointD> GetRenderDataCore(int viewportPixelWidth, FRange? visibleXRange)
    {
        lock (SyncRoot)
        {
            var count = _data.Count;
            var start = 0;
            var end = count;
            if (visibleXRange.HasValue && TryGetIndexRange(visibleXRange.Value.Min, visibleXRange.Value.Max, out var first, out var last))
            {
                start = Math.Max(0, first - 1);
                end = Math.Min(count, last + 1);
            }

            var sliceCount = end - start;
            if (!_enableAutoResampling || _resampler == null || count <= _autoResampleThreshold || sliceCount <= _autoResampleThreshold)
            {
                return sliceCount == count
                    ? _trackedData
                    : new ListSegment<PointD>(_data, start, sliceCount);
            }

            if (_cachedResampledData != null &&
                _cacheVersion == DataVersion &&
                _cacheCount == count &&
                _cacheWidth == viewportPixelWidth &&
                _cacheStart == start &&
                _cacheEnd == end)
            {
                return _cachedResampledData;
            }

            var source = sliceCount == count ? _readOnlyData : new ListSegment<PointD>(_data, start, sliceCount);
            var result = _resampler.Resample(source, OptimalPointCount(viewportPixelWidth, sliceCount));

            _cachedResampledData = result;
            _cacheVersion = DataVersion;
            _cacheCount = count;
            _cacheWidth = viewportPixelWidth;
            _cacheStart = start;
            _cacheEnd = end;
            _lastSourceCount = sliceCount;

            return result;
        }
    }

    /// <summary>
    /// Calculates optimal point count based on viewport pixel width.
    /// </summary>
    protected int CalculateOptimalPointCount(int viewportPixelWidth)
    {
        return OptimalPointCount(viewportPixelWidth, _data.Count);
    }

    private static int OptimalPointCount(int viewportPixelWidth, int sourceCount)
    {
        var baseTarget = viewportPixelWidth * 2;
        var minPoints = Math.Min(100, sourceCount);
        var maxPoints = Math.Min(5000, sourceCount);
        return Math.Max(minPoints, Math.Min(maxPoints, baseTarget));
    }

    /// <summary>
    /// Monotonic version incremented on every data mutation through the series API.
    /// </summary>
    public int DataVersion { get; private set; }

    /// <summary>
    /// Invalidates the resampling cache, forcing recalculation on next render, and notifies hosts.
    /// </summary>
    public void InvalidateCache()
    {
        lock (SyncRoot)
        {
            _sortState = SortUnknown;
            InvalidateRenderCache();
        }

        NotifyChanged();
    }

    /// <summary>
    /// Resets the render cache and bumps <see cref="DataVersion"/> without raising <see cref="SeriesBase.Changed"/>.
    /// </summary>
    protected void InvalidateRenderCache()
    {
        _cachedResampledData = null;
        _cacheVersion = -1;
        DataVersion++;
    }

    /// <summary>
    /// Keeps the X-ordering knowledge up to date after points were appended at <paramref name="firstNewIndex"/>.
    /// </summary>
    protected void TrackAppendedPoints(int firstNewIndex)
    {
        if (_sortState != SortedByX)
        {
            return;
        }

        for (var i = Math.Max(firstNewIndex, 0); i < _data.Count; i++)
        {
            var ordered = i == 0 ? !double.IsNaN(_data[0].X) : IsOrdered(_data[i - 1].X, _data[i].X);
            if (!ordered)
            {
                _sortState = NotSortedByX;
                return;
            }
        }
    }

    /// <summary>
    /// Finds the points whose X lies in [<paramref name="minX"/>, <paramref name="maxX"/>]:
    /// indices [<paramref name="start"/>, <paramref name="end"/>) found by binary search.
    /// </summary>
    internal bool TryGetIndexRange(double minX, double maxX, out int start, out int end)
    {
        if (!IsSortedByX() || double.IsNaN(minX) || double.IsNaN(maxX))
        {
            start = 0;
            end = 0;
            return false;
        }

        start = LowerBound(minX);
        end = Math.Max(start, UpperBound(maxX));
        return true;
    }

    /// <summary>
    /// Returns whether the backing data is sorted by X. Call under <see cref="SeriesBase.SyncRoot"/>.
    /// </summary>
    protected bool IsSortedByXLocked()
    {
        return IsSortedByX();
    }

    /// <summary>
    /// Finds the first index whose X &gt;= <paramref name="value"/> (requires sorted data). Call under <see cref="SeriesBase.SyncRoot"/>.
    /// </summary>
    protected int LowerBoundLocked(double value)
    {
        return LowerBound(value);
    }

    private bool IsSortedByX()
    {
        if (_sortState == SortUnknown)
        {
            var sorted = _data.Count == 0 || !double.IsNaN(_data[0].X);
            for (var i = 1; sorted && i < _data.Count; i++)
            {
                sorted = IsOrdered(_data[i - 1].X, _data[i].X);
            }

            _sortState = sorted ? SortedByX : NotSortedByX;
        }

        return _sortState == SortedByX;
    }

    private static bool IsOrdered(double previous, double next)
    {
        return next >= previous;
    }

    private int LowerBound(double value)
    {
        var lo = 0;
        var hi = _data.Count;
        while (lo < hi)
        {
            var mid = lo + ((hi - lo) >> 1);
            if (_data[mid].X < value)
            {
                lo = mid + 1;
            }
            else
            {
                hi = mid;
            }
        }

        return lo;
    }

    private int UpperBound(double value)
    {
        var lo = 0;
        var hi = _data.Count;
        while (lo < hi)
        {
            var mid = lo + ((hi - lo) >> 1);
            if (_data[mid].X <= value)
            {
                lo = mid + 1;
            }
            else
            {
                hi = mid;
            }
        }

        return lo;
    }

    /// <summary>
    /// Adds a point to the series and invalidates cache.
    /// </summary>
    public virtual void AddPoint(PointD point)
    {
        lock (SyncRoot)
        {
            _data.Add(point);
            TrackAppendedPoints(_data.Count - 1);
            InvalidateRenderCache();
        }

        NotifyChanged();
    }

    /// <summary>
    /// Adds multiple points to the series and invalidates cache.
    /// </summary>
    public virtual void AddPoints(IEnumerable<PointD> points)
    {
        var batch = points as IList<PointD> ?? new List<PointD>(points);
        lock (SyncRoot)
        {
            var first = _data.Count;
            AppendBatchLocked(batch);
            TrackAppendedPoints(first);
            InvalidateRenderCache();
        }

        NotifyChanged();
    }

    /// <summary>
    /// Replaces the whole series content in a single operation and invalidates cache.
    /// </summary>
    public virtual void ReplacePoints(IEnumerable<PointD> points)
    {
        if (ReferenceEquals(points, _data) || ReferenceEquals(points, _trackedData))
        {
            InvalidateCache();
            return;
        }

        var batch = points as IList<PointD> ?? new List<PointD>(points);
        lock (SyncRoot)
        {
            _data.Clear();
            AppendBatchLocked(batch);
            _sortState = SortUnknown;
            InvalidateRenderCache();
        }

        NotifyChanged();
    }

    /// <summary>
    /// Clears all data and invalidates cache.
    /// </summary>
    public void Clear()
    {
        lock (SyncRoot)
        {
            _data.Clear();
            _sortState = SortedByX;
            InvalidateRenderCache();
        }

        NotifyChanged();
    }

    /// <summary>
    /// Gets the X extent of the data; O(1) when the data is sorted by X and finite.
    /// </summary>
    public virtual FRange GetXRange()
    {
        lock (SyncRoot)
        {
            if (_data.Count == 0)
            {
                return new FRange(0, 0);
            }

            if (IsSortedByX())
            {
                var firstX = _data[0].X;
                var lastX = _data[_data.Count - 1].X;
                if (ValidationHelper.IsFinite(firstX) && ValidationHelper.IsFinite(lastX))
                {
                    return new FRange(firstX, lastX);
                }
            }

            var (min, max) = DataHelper.GetMinMax(_data, p => p.X);
            return new FRange(min, max);
        }
    }

    /// <summary>
    /// Gets the Y extent of the data.
    /// </summary>
    public virtual FRange GetYRange()
    {
        lock (SyncRoot)
        {
            if (_data.Count == 0)
            {
                return new FRange(0, 0);
            }

            var (min, max) = DataHelper.GetMinMax(_data, p => p.Y);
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

    /// <summary>
    /// Gets resampling statistics if available.
    /// </summary>
    public ResamplingStats? GetLastResamplingStats()
    {
        lock (SyncRoot)
        {
            if (_resampler is LttbResampler lttb && _cachedResampledData != null)
            {
                return lttb.GetLastStats(_lastSourceCount, _cachedResampledData.Count);
            }

            return null;
        }
    }

    /// <summary>
    /// Creates a high-performance LineSeries optimized for large datasets.
    /// </summary>
    public static LineSeries CreateHighPerformance(IEnumerable<PointD> points, string? title = null, int autoResampleThreshold = 1000)
    {
        var series = new LineSeries(points)
        {
            Title = title,
            AutoResampleThreshold = autoResampleThreshold,
            EnableAutoResampling = true,
            Resampler = new LttbResampler()
        };
        return series;
    }

    private void AppendBatchLocked(IList<PointD> batch)
    {
        if (_data is List<PointD> list)
        {
            list.AddRange(batch);
        }
        else if (_data is PointRingBuffer ring)
        {
            ring.AddRange(batch);
        }
        else
        {
            for (var i = 0; i < batch.Count; i++)
            {
                _data.Add(batch[i]);
            }
        }
    }
}
