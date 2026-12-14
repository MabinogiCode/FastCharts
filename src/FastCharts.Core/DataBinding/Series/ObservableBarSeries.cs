using System;
using System.Collections;
using System.Collections.Generic;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;

namespace FastCharts.Core.DataBinding.Series;

/// <summary>
/// Bar series with observable data binding (MVVM).
/// Inherits <see cref="BarSeries"/>, so it renders and participates in range
/// calculation like any other series while staying synchronized with its
/// <see cref="ItemsSource"/> (reference or value types) through X/Y property paths.
/// String/category X values are mapped to sequential indexes automatically.
/// </summary>
public class ObservableBarSeries : BarSeries, IObservableSeries, IDisposable
{
    private readonly SeriesDataBinder _binder;

    /// <summary>
    /// Initializes a new instance of the <see cref="ObservableBarSeries"/> class.
    /// </summary>
    public ObservableBarSeries()
    {
        _binder = new SeriesDataBinder(ApplyPoints, () => Data.Count)
        {
            CustomConverter = ConvertItems
        };
        _binder.DataBindingUpdated += (_, args) => DataBindingUpdated?.Invoke(this, args);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ObservableBarSeries"/> class with a data source.
    /// </summary>
    /// <param name="itemsSource">Data source (classes or structs).</param>
    /// <param name="xPath">Property path for X values (numbers or categories).</param>
    /// <param name="yPath">Property path for Y values (heights).</param>
    public ObservableBarSeries(IEnumerable? itemsSource, string xPath, string yPath)
        : this()
    {
        _binder.Configure(itemsSource, xPath, yPath);
    }

    /// <inheritdoc />
    public event EventHandler<DataBindingUpdatedEventArgs>? DataBindingUpdated;

    /// <inheritdoc />
    public IEnumerable? ItemsSource
    {
        get => _binder.ItemsSource;
        set => _binder.ItemsSource = value;
    }

    /// <inheritdoc />
    public string? XPath
    {
        get => _binder.XPath;
        set => _binder.XPath = value;
    }

    /// <inheritdoc />
    public string? YPath
    {
        get => _binder.YPath;
        set => _binder.YPath = value;
    }

    /// <inheritdoc />
    public bool AutoRefresh
    {
        get => _binder.AutoRefresh;
        set => _binder.AutoRefresh = value;
    }

    /// <inheritdoc />
    public TimeSpan RefreshThrottle
    {
        get => _binder.RefreshThrottle;
        set => _binder.RefreshThrottle = value;
    }

    /// <inheritdoc />
    public void RefreshData()
    {
        _binder.RefreshNow();
    }

    /// <summary>
    /// Gets or sets the property path resolver used for data binding.
    /// </summary>
    public IPropertyPathResolver PropertyPathResolver
    {
        get => _binder.PropertyPathResolver;
        set => _binder.PropertyPathResolver = value;
    }

    /// <summary>
    /// Converts source items to points; string categories fall back to their index.
    /// </summary>
    private IReadOnlyList<PointD> ConvertItems(IEnumerable items)
    {
        var result = items is ICollection collection ? new List<PointD>(collection.Count) : new List<PointD>();
        var resolver = _binder.PropertyPathResolver;
        var index = 0;

        foreach (var item in items)
        {
            if (item == null)
            {
                index++;
                continue;
            }

            var xValue = resolver.GetValue(item, XPath);
            var yValue = resolver.GetValue(item, YPath);

            var x = DataBindingConverter.IsValidCoordinate(xValue)
                ? DataBindingConverter.ToDouble(xValue)
                : index;

            if (DataBindingConverter.IsValidCoordinate(yValue))
            {
                result.Add(new PointD(x, DataBindingConverter.ToDouble(yValue)));
            }

            index++;
        }

        return result;
    }

    private void ApplyPoints(IReadOnlyList<PointD> points)
    {
        lock (SyncRoot)
        {
            Data.Clear();
            for (var i = 0; i < points.Count; i++)
            {
                Data.Add(new BarPoint(points[i].X, points[i].Y));
            }
        }

        NotifyChanged();
    }

    /// <summary>
    /// Gets the data points for rendering.
    /// </summary>
    public IEnumerable<BarPoint> GetRenderPoints()
    {
        return Data;
    }

    /// <summary>
    /// Gets a human-readable summary of the series.
    /// </summary>
    public override string ToString()
    {
        var sourceType = _binder.ItemsSource?.GetType().Name ?? "null";
        return $"ObservableBarSeries: {Data.Count} bars from {sourceType} (X: {XPath}, Y: {YPath})";
    }

    /// <summary>
    /// Releases data-binding subscriptions.
    /// </summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Releases data-binding subscriptions.
    /// </summary>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _binder.Dispose();
        }
    }
}
