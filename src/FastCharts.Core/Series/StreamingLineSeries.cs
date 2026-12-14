using System;
using System.Collections.Generic;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Primitives;
using FastCharts.Core.Resampling;
using FastCharts.Core.Utilities;

namespace FastCharts.Core.Series;

/// <summary>
/// High-performance streaming line series with O(1) circular-buffer FIFO trimming and rolling window support.
/// Appending is thread-safe with respect to rendering (see <see cref="SeriesBase.SyncRoot"/>);
/// events are raised after the lock is released, on the appending thread.
/// </summary>
public class StreamingLineSeries : LineSeries, IStreamingSeries
{
    private readonly PointRingBuffer _ring;
    private int? _maxPointCount;
    private TimeSpan? _rollingWindowDuration;
    private DateTime _referenceTime = DateTime.UtcNow;
    private bool _hasReferenceTime;

    /// <summary>
    /// Creates a new streaming line series.
    /// </summary>
    /// <param name="maxPointCount">Maximum points to keep (null = unlimited; must be &gt;= 1 if specified).</param>
    /// <param name="rollingWindow">Rolling window duration (null = no time-based trimming).</param>
    public StreamingLineSeries(int? maxPointCount = null, TimeSpan? rollingWindow = null)
        : this(new PointRingBuffer(Math.Min(ValidateMaxPointCount(maxPointCount) ?? 1024, 65536)), maxPointCount, rollingWindow)
    {
    }

    /// <summary>
    /// Creates a streaming series from existing data.
    /// </summary>
    public StreamingLineSeries(IEnumerable<PointD> initialData, int? maxPointCount = null, TimeSpan? rollingWindow = null)
        : this(maxPointCount, rollingWindow)
    {
        if (initialData != null)
        {
            var batch = initialData as IList<PointD> ?? new List<PointD>(initialData);
            lock (SyncRoot)
            {
                _ring.AddRange(batch);
                TrackAppendedPoints(0);
                for (var i = 0; i < _ring.Count; i++)
                {
                    UpdateReferenceTimeLocked(_ring[i].X);
                }

                TrimToWindowInternal();
                InvalidateRenderCache();
            }
        }
    }

    private StreamingLineSeries(PointRingBuffer ring, int? maxPointCount, TimeSpan? rollingWindow)
        : base(ring, ring)
    {
        _ring = ring;
        _maxPointCount = ValidateMaxPointCount(maxPointCount);
        _rollingWindowDuration = rollingWindow;

        EnableAutoResampling = true;
        AutoResampleThreshold = 1000;
        Resampler = new LttbResampler();
    }

    /// <summary>
    /// Gets or sets the maximum number of points to keep in the series (null = unlimited; must be &gt;= 1 if specified).
    /// </summary>
    public int? MaxPointCount
    {
        get
        {
            lock (SyncRoot)
            {
                return _maxPointCount;
            }
        }
        set
        {
            var validated = ValidateMaxPointCount(value);
            lock (SyncRoot)
            {
                _maxPointCount = validated;
            }

            if (validated.HasValue)
            {
                TrimToWindow();
            }
        }
    }

    /// <summary>
    /// Gets or sets the rolling window duration.
    /// </summary>
    public TimeSpan? RollingWindowDuration
    {
        get
        {
            lock (SyncRoot)
            {
                return _rollingWindowDuration;
            }
        }
        set
        {
            lock (SyncRoot)
            {
                _rollingWindowDuration = value;
            }

            if (value.HasValue)
            {
                TrimToWindow();
            }
        }
    }

    /// <summary>
    /// Gets the current point count.
    /// </summary>
    public int PointCount
    {
        get
        {
            lock (SyncRoot)
            {
                return _ring.Count;
            }
        }
    }

    /// <summary>
    /// Gets the age of the oldest point in the series.
    /// </summary>
    public TimeSpan? OldestPointAge
    {
        get
        {
            var minX = double.PositiveInfinity;
            lock (SyncRoot)
            {
                if (_ring.Count == 0)
                {
                    return null;
                }

                if (IsSortedByXLocked())
                {
                    minX = _ring[0].X;
                }
                else
                {
                    for (var i = 0; i < _ring.Count; i++)
                    {
                        if (_ring[i].X < minX)
                        {
                            minX = _ring[i].X;
                        }
                    }
                }
            }

            var oldestTime = FromOADateSafe(minX);
            return oldestTime.HasValue ? DateTime.UtcNow - oldestTime.Value : null;
        }
    }

    /// <summary>
    /// Event raised when points are added to the series.
    /// </summary>
    public event EventHandler<StreamingDataEventArgs>? PointsAdded;

    /// <summary>
    /// Event raised when points are removed from the series.
    /// </summary>
    public event EventHandler<StreamingDataEventArgs>? PointsRemoved;

    /// <inheritdoc />
    public override void AddPoint(PointD point)
    {
        AppendPoint(point);
    }

    /// <inheritdoc />
    public override void AddPoints(IEnumerable<PointD> points)
    {
        AppendPoints(points);
    }

    /// <inheritdoc />
    public override void ReplacePoints(IEnumerable<PointD> points)
    {
        if (ReferenceEquals(points, Data))
        {
            TrimToWindow();
            InvalidateCache();
            return;
        }

        var batch = points == null ? Array.Empty<PointD>() : points as IList<PointD> ?? new List<PointD>(points);
        int count;
        int removed;
        lock (SyncRoot)
        {
            _ring.Clear();
            _hasReferenceTime = false;
            _ring.AddRange(batch);
            TrackAppendedPoints(0);
            for (var i = 0; i < _ring.Count; i++)
            {
                UpdateReferenceTimeLocked(_ring[i].X);
            }

            removed = TrimToWindowInternal();
            InvalidateRenderCache();
            count = _ring.Count;
        }

        RaiseAppended(count, batch.Count, removed);
    }

    /// <summary>
    /// Appends a new data point in O(1) time without shifting elements.
    /// </summary>
    public void AppendPoint(PointD point)
    {
        int count;
        int removed;
        lock (SyncRoot)
        {
            _ring.Add(point);
            UpdateReferenceTimeLocked(point.X);
            removed = CompleteAppendLocked(addedCount: 1, out count);
        }

        RaiseAppended(count, addedCount: 1, removed);
    }

    /// <summary>
    /// Appends multiple data points efficiently with batched window management.
    /// </summary>
    public void AppendPoints(IEnumerable<PointD> points)
    {
        if (points == null)
        {
            return;
        }

        var batch = points as IList<PointD> ?? new List<PointD>(points);
        if (batch.Count == 0)
        {
            return;
        }

        var maxX = double.NegativeInfinity;
        for (var i = 0; i < batch.Count; i++)
        {
            if (batch[i].X > maxX)
            {
                maxX = batch[i].X;
            }
        }

        int count;
        int removed;
        lock (SyncRoot)
        {
            _ring.AddRange(batch);
            UpdateReferenceTimeLocked(maxX);
            removed = CompleteAppendLocked(batch.Count, out count);
        }

        RaiseAppended(count, batch.Count, removed);
    }

    /// <summary>
    /// Trims old data points based on current window settings.
    /// </summary>
    public void TrimToWindow()
    {
        int removedCount;
        int count;
        lock (SyncRoot)
        {
            removedCount = TrimToWindowInternal();
            if (removedCount > 0)
            {
                InvalidateRenderCache();
            }

            count = _ring.Count;
        }

        if (removedCount > 0)
        {
            NotifyChanged();
            PointsRemoved?.Invoke(this, new StreamingDataEventArgs(count, 0, removedCount));
        }
    }

    /// <summary>
    /// Appends a real-time data point with current timestamp.
    /// </summary>
    public void AppendRealTimePoint(double yValue, DateTime? timestamp = null)
    {
        var time = timestamp ?? DateTime.UtcNow;
        AppendPoint(new PointD(time.ToOADate(), yValue));
    }

    /// <summary>
    /// Appends multiple real-time points with timestamps.
    /// </summary>
    public void AppendRealTimePoints(IEnumerable<(DateTime timestamp, double value)> values)
    {
        if (values == null)
        {
            return;
        }

        var batch = new List<PointD>();
        var latest = DateTime.MinValue;

        foreach (var (timestamp, value) in values)
        {
            batch.Add(new PointD(timestamp.ToOADate(), value));
            if (timestamp > latest)
            {
                latest = timestamp;
            }
        }

        if (batch.Count == 0)
        {
            return;
        }

        int count;
        int removed;
        lock (SyncRoot)
        {
            _ring.AddRange(batch);
            if (!_hasReferenceTime || latest > _referenceTime)
            {
                _referenceTime = latest;
                _hasReferenceTime = true;
            }

            removed = CompleteAppendLocked(batch.Count, out count);
        }

        RaiseAppended(count, batch.Count, removed);
    }

    /// <summary>
    /// Creates a streaming series optimized for real-time data.
    /// </summary>
    public static StreamingLineSeries CreateRealTime(int maxPoints = 10_000, TimeSpan? rollingWindow = null, string? title = null)
    {
        var series = new StreamingLineSeries(maxPoints, rollingWindow ?? TimeSpan.FromHours(1))
        {
            Title = title ?? "Real-time Data",
            StrokeThickness = 1.5,
            EnableAutoResampling = true,
            AutoResampleThreshold = 2000
        };

        return series;
    }

    private int CompleteAppendLocked(int addedCount, out int count)
    {
        TrackAppendedPoints(_ring.Count - addedCount);
        var removedCount = TrimToWindowInternal();
        InvalidateRenderCache();
        count = _ring.Count;
        return removedCount;
    }

    private void RaiseAppended(int count, int addedCount, int removedCount)
    {
        NotifyChanged();
        PointsAdded?.Invoke(this, new StreamingDataEventArgs(count, addedCount, 0));

        if (removedCount > 0)
        {
            PointsRemoved?.Invoke(this, new StreamingDataEventArgs(count, 0, removedCount));
        }
    }

    private int TrimToWindowInternal()
    {
        var initialCount = _ring.Count;

        // O(1) FIFO count-based trim
        if (_maxPointCount.HasValue && _ring.Count > _maxPointCount.Value)
        {
            var pointsToRemove = _ring.Count - _maxPointCount.Value;
            _ring.RemoveFirst(pointsToRemove);
        }

        // O(log N) time-based trim when sorted, zero-allocation scan otherwise
        if (_rollingWindowDuration.HasValue && _ring.Count > 0)
        {
            var duration = _rollingWindowDuration.Value;
            if (duration < TimeSpan.Zero)
            {
                duration = TimeSpan.Zero;
            }

            var cutoffDate = _referenceTime.Ticks > duration.Ticks
                ? _referenceTime - duration
                : DateTime.MinValue;
            var cutoffTime = cutoffDate.Year < 100 ? -657434.0 : cutoffDate.ToOADate();

            if (IsSortedByXLocked())
            {
                var firstValid = LowerBoundLocked(cutoffTime);
                if (firstValid > 0)
                {
                    _ring.RemoveFirst(firstValid);
                }
            }
            else
            {
                _ring.RemoveWhereXLessThan(cutoffTime);
            }
        }

        return initialCount - _ring.Count;
    }

    private void UpdateReferenceTimeLocked(double x)
    {
        var time = FromOADateSafe(x);
        if (time.HasValue && (!_hasReferenceTime || time.Value > _referenceTime))
        {
            _referenceTime = time.Value;
            _hasReferenceTime = true;
        }
    }

    private static int? ValidateMaxPointCount(int? value)
    {
        if (value.HasValue && value.Value < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(value), value.Value, "MaxPointCount must be at least 1.");
        }

        return value;
    }

    private static DateTime? FromOADateSafe(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value) || value < -657435.0 || value > 2958465.999999)
        {
            return null;
        }

        try
        {
            return DateTime.FromOADate(value);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
