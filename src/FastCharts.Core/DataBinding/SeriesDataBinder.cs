using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Threading;
using FastCharts.Core.Primitives;

namespace FastCharts.Core.DataBinding;

/// <summary>
/// Reusable data-binding engine for chart series.
/// Watches an items source (<see cref="INotifyCollectionChanged"/>) and its items (<see cref="INotifyPropertyChanged"/>),
/// converts items to points via X/Y property paths, and pushes refreshed point lists to the
/// owning series. Honors <see cref="RefreshThrottle"/> to coalesce refresh storms without external Rx dependencies.
/// </summary>
public sealed class SeriesDataBinder : IDisposable
{
    private readonly Action<IReadOnlyList<PointD>> _applyPoints;
    private readonly Func<int> _getPointCount;
    private readonly Action<IReadOnlyList<PointD>>? _appendPoints;
    private readonly HashSet<INotifyPropertyChanged> _observedItems = new HashSet<INotifyPropertyChanged>();
    private readonly object _timerGate = new object();

    private Timer? _throttleTimer;
    private bool _throttleArmed;
    private IEnumerable? _itemsSource;
    private INotifyCollectionChanged? _subscribedCollection;
    private string? _xPath;
    private string? _yPath;
    private string[] _xPathSegments = Array.Empty<string>();
    private string[] _yPathSegments = Array.Empty<string>();
    private bool _autoRefresh = true;
    private TimeSpan _refreshThrottle = TimeSpan.Zero;
    private bool _disposed;

    /// <summary>
    /// Creates a binder.
    /// </summary>
    /// <param name="applyPoints">Callback that stores converted points into the series.</param>
    /// <param name="getPointCount">Callback returning the series' current point count.</param>
    /// <param name="appendPoints">Optional callback for O(k) incremental appends when items are added at the end.</param>
    public SeriesDataBinder(
        Action<IReadOnlyList<PointD>> applyPoints,
        Func<int> getPointCount,
        Action<IReadOnlyList<PointD>>? appendPoints = null)
    {
        _applyPoints = applyPoints ?? throw new ArgumentNullException(nameof(applyPoints));
        _getPointCount = getPointCount ?? throw new ArgumentNullException(nameof(getPointCount));
        _appendPoints = appendPoints;
        RefreshContext = SynchronizationContext.Current;
    }

    /// <summary>
    /// Property path resolver. Defaults to the cached compiled resolver.
    /// </summary>
    public IPropertyPathResolver PropertyPathResolver { get; set; } = CachedPropertyPathResolver.Instance;

    /// <summary>
    /// Synchronization context used to deliver throttled refreshes. Defaults to the context captured on construction.
    /// </summary>
    public SynchronizationContext? RefreshContext { get; set; }

    /// <summary>
    /// Raised after each refresh with delta information.
    /// </summary>
    public event EventHandler<DataBindingUpdatedEventArgs>? DataBindingUpdated;

    /// <summary>
    /// Raised when an exception occurs during a data-binding refresh instead of failing silently.
    /// </summary>
    public event EventHandler<Exception>? BindingError;

    /// <summary>
    /// Source collection. When it implements <see cref="INotifyCollectionChanged"/>, updates are automatic.
    /// </summary>
    public IEnumerable? ItemsSource
    {
        get => _itemsSource;
        set
        {
            if (_disposed || ReferenceEquals(_itemsSource, value))
            {
                return;
            }

            _itemsSource = value;
            SubscribeToSource();

            if (_autoRefresh)
            {
                Refresh();
            }
        }
    }

    /// <summary>
    /// Property path for X values (e.g. "Time" or "Sample.Timestamp").
    /// </summary>
    public string? XPath
    {
        get => _xPath;
        set
        {
            if (_disposed || _xPath == value)
            {
                return;
            }

            _xPath = value;
            _xPathSegments = string.IsNullOrEmpty(value) ? Array.Empty<string>() : value!.Split('.');

            if (_autoRefresh)
            {
                Refresh();
            }
        }
    }

    /// <summary>
    /// Property path for Y values.
    /// </summary>
    public string? YPath
    {
        get => _yPath;
        set
        {
            if (_disposed || _yPath == value)
            {
                return;
            }

            _yPath = value;
            _yPathSegments = string.IsNullOrEmpty(value) ? Array.Empty<string>() : value!.Split('.');

            if (_autoRefresh)
            {
                Refresh();
            }
        }
    }

    /// <summary>
    /// When true (default), source changes refresh the series automatically.
    /// </summary>
    public bool AutoRefresh
    {
        get => _autoRefresh;
        set
        {
            if (_disposed || _autoRefresh == value)
            {
                return;
            }

            _autoRefresh = value;

            if (value)
            {
                SubscribeToSource();
                Refresh();
            }
            else
            {
                UnsubscribeFromSource();
            }
        }
    }

    /// <summary>
    /// Coalescing window for automatic refreshes. Zero (default) refreshes synchronously;
    /// a positive value batches rapid changes into a single refresh.
    /// </summary>
    public TimeSpan RefreshThrottle
    {
        get => _refreshThrottle;
        set
        {
            if (_disposed || _refreshThrottle == value)
            {
                return;
            }

            _refreshThrottle = value < TimeSpan.Zero ? TimeSpan.Zero : value;
            if (_refreshThrottle == TimeSpan.Zero)
            {
                DisposeThrottleTimer();
            }
        }
    }

    /// <summary>
    /// Converter hook: turn source items into points.
    /// </summary>
    public Func<IEnumerable, IReadOnlyList<PointD>>? CustomConverter { get; set; }

    /// <summary>
    /// Configures XPath, YPath and ItemsSource in one batch with a single refresh.
    /// </summary>
    public void Configure(IEnumerable? itemsSource, string? xPath, string? yPath)
    {
        if (_disposed)
        {
            return;
        }

        _xPath = xPath;
        _xPathSegments = string.IsNullOrEmpty(xPath) ? Array.Empty<string>() : xPath!.Split('.');
        _yPath = yPath;
        _yPathSegments = string.IsNullOrEmpty(yPath) ? Array.Empty<string>() : yPath!.Split('.');
        _itemsSource = itemsSource;
        SubscribeToSource();

        if (_autoRefresh)
        {
            Refresh();
        }
    }

    /// <summary>
    /// Converts the current source and applies points to the series (throttled when <see cref="RefreshThrottle"/> &gt; 0).
    /// </summary>
    public void Refresh()
    {
        if (_disposed)
        {
            return;
        }

        if (_refreshThrottle > TimeSpan.Zero)
        {
            ScheduleThrottledRefresh();
        }
        else
        {
            RefreshNow();
        }
    }

    /// <summary>
    /// Forces a synchronous refresh, bypassing the throttle window.
    /// </summary>
    public void RefreshNow()
    {
        if (_disposed)
        {
            return;
        }

        try
        {
            var points = _itemsSource == null ? Array.Empty<PointD>() : ConvertToPoints(_itemsSource);
            var oldCount = _getPointCount();

            _applyPoints(points);

            var newCount = _getPointCount();
            DataBindingUpdated?.Invoke(this, new DataBindingUpdatedEventArgs
            {
                ItemsAdded = Math.Max(0, newCount - oldCount),
                ItemsRemoved = Math.Max(0, oldCount - newCount),
                ItemsUpdated = 0,
                TotalItems = newCount,
                UpdateType = DataBindingUpdateType.FullRefresh
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"FastCharts data binding refresh failed: {ex.Message}");
            BindingError?.Invoke(this, ex);
        }
    }

    private void ScheduleThrottledRefresh()
    {
        lock (_timerGate)
        {
            if (_disposed || _throttleArmed)
            {
                return;
            }

            _throttleArmed = true;
            if (_throttleTimer == null)
            {
                _throttleTimer = new Timer(OnThrottleTimerElapsed, null, _refreshThrottle, Timeout.InfiniteTimeSpan);
            }
            else
            {
                _throttleTimer.Change(_refreshThrottle, Timeout.InfiniteTimeSpan);
            }
        }
    }

    private void OnThrottleTimerElapsed(object? state)
    {
        lock (_timerGate)
        {
            _throttleArmed = false;
            if (_disposed)
            {
                return;
            }
        }

        var ctx = RefreshContext;
        if (ctx != null)
        {
            ctx.Post(static s => ((SeriesDataBinder)s!).RefreshNow(), this);
        }
        else
        {
            RefreshNow();
        }
    }

    private void DisposeThrottleTimer()
    {
        lock (_timerGate)
        {
            _throttleArmed = false;
            _throttleTimer?.Dispose();
            _throttleTimer = null;
        }
    }

    private IReadOnlyList<PointD> ConvertToPoints(IEnumerable items)
    {
        if (CustomConverter != null)
        {
            return CustomConverter(items);
        }

        var result = items is ICollection collection ? new List<PointD>(collection.Count) : new List<PointD>();
        var resolver = PropertyPathResolver;

        foreach (var item in items)
        {
            if (item == null)
            {
                continue;
            }

            var xValue = resolver.GetValue(item, _xPath);
            var yValue = resolver.GetValue(item, _yPath);

            if (DataBindingConverter.TryToDouble(xValue, out var x) &&
                DataBindingConverter.TryToDouble(yValue, out var y))
            {
                result.Add(new PointD(x, y));
            }
        }

        return result;
    }

    private void SubscribeToSource()
    {
        UnsubscribeFromSource();

        if (_disposed || !_autoRefresh || _itemsSource == null)
        {
            return;
        }

        if (_itemsSource is INotifyCollectionChanged notifyingCollection)
        {
            notifyingCollection.CollectionChanged += OnCollectionChanged;
            _subscribedCollection = notifyingCollection;
        }

        AttachItemListeners();
    }

    private void UnsubscribeFromSource()
    {
        if (_subscribedCollection != null)
        {
            _subscribedCollection.CollectionChanged -= OnCollectionChanged;
            _subscribedCollection = null;
        }

        DetachItemListeners();
    }

    private void AttachItemListeners()
    {
        if (_itemsSource == null)
        {
            return;
        }

        foreach (var item in _itemsSource)
        {
            if (item is INotifyPropertyChanged notifying && _observedItems.Add(notifying))
            {
                notifying.PropertyChanged += OnItemPropertyChanged;
            }
        }
    }

    private void DetachItemListeners()
    {
        foreach (var item in _observedItems)
        {
            item.PropertyChanged -= OnItemPropertyChanged;
        }

        _observedItems.Clear();
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (_disposed)
        {
            return;
        }

        switch (args.Action)
        {
            case NotifyCollectionChangedAction.Add:
                AttachItems(args.NewItems);
                if (_autoRefresh && TryIncrementalAdd(args))
                {
                    return;
                }

                break;
            case NotifyCollectionChangedAction.Remove:
                DetachItems(args.OldItems);
                break;
            case NotifyCollectionChangedAction.Replace:
                DetachItems(args.OldItems);
                AttachItems(args.NewItems);
                break;
            case NotifyCollectionChangedAction.Reset:
                DetachItemListeners();
                AttachItemListeners();
                break;
            case NotifyCollectionChangedAction.Move:
                break;
            default:
                break;
        }

        if (_autoRefresh)
        {
            Refresh();
        }
    }

    private bool TryIncrementalAdd(NotifyCollectionChangedEventArgs args)
    {
        // Fast path: synchronous append at the end of a standard X/Y bound collection avoids O(N^2) rebuilds
        if (_appendPoints == null ||
            CustomConverter != null ||
            _refreshThrottle > TimeSpan.Zero ||
            args.NewItems == null ||
            args.NewItems.Count == 0 ||
            args.NewStartingIndex < 0)
        {
            return false;
        }

        if (_itemsSource is not ICollection collection || args.NewStartingIndex + args.NewItems.Count != collection.Count)
        {
            return false;
        }

        var oldCount = _getPointCount();
        if (oldCount != args.NewStartingIndex)
        {
            return false;
        }

        var appended = ConvertToPoints(args.NewItems);
        if (appended.Count == 0)
        {
            return true;
        }

        _appendPoints(appended);
        var newCount = _getPointCount();
        DataBindingUpdated?.Invoke(this, new DataBindingUpdatedEventArgs
        {
            ItemsAdded = appended.Count,
            ItemsRemoved = 0,
            ItemsUpdated = 0,
            TotalItems = newCount,
            UpdateType = DataBindingUpdateType.Incremental
        });
        return true;
    }

    private void AttachItems(IList? items)
    {
        if (items == null)
        {
            return;
        }

        for (var i = 0; i < items.Count; i++)
        {
            if (items[i] is INotifyPropertyChanged notifying && _observedItems.Add(notifying))
            {
                notifying.PropertyChanged += OnItemPropertyChanged;
            }
        }
    }

    private void DetachItems(IList? items)
    {
        if (items == null)
        {
            return;
        }

        for (var i = 0; i < items.Count; i++)
        {
            if (items[i] is INotifyPropertyChanged notifying && _observedItems.Remove(notifying))
            {
                notifying.PropertyChanged -= OnItemPropertyChanged;
            }
        }
    }

    private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (_disposed || !_autoRefresh)
        {
            return;
        }

        if (IsRelevantPropertyChange(args.PropertyName))
        {
            Refresh();
        }
    }

    private bool IsRelevantPropertyChange(string? propertyName)
    {
        if (string.IsNullOrEmpty(propertyName))
        {
            return true;
        }

        return ContainsSegment(_xPathSegments, propertyName!) || ContainsSegment(_yPathSegments, propertyName!);
    }

    private static bool ContainsSegment(string[] segments, string propertyName)
    {
        for (var i = 0; i < segments.Length; i++)
        {
            if (string.Equals(segments[i], propertyName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Detaches all source subscriptions and disposes the throttle timer.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        DisposeThrottleTimer();
        UnsubscribeFromSource();
    }
}
