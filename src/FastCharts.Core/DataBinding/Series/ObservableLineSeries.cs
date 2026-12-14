using System;
using System.Collections;
using System.Collections.Generic;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;

namespace FastCharts.Core.DataBinding.Series;

/// <summary>
/// Line series with observable data binding (MVVM).
/// Inherits <see cref="LineSeries"/>, so it renders, resamples (LTTB) and participates in
/// range calculation like any other series while staying synchronized with its
/// <see cref="ItemsSource"/> (reference or value types) through X/Y property paths.
/// </summary>
public class ObservableLineSeries : LineSeries, IObservableSeries, IDisposable
{
    private readonly SeriesDataBinder _binder;

    /// <summary>
    /// Initializes a new instance of the <see cref="ObservableLineSeries"/> class.
    /// </summary>
    public ObservableLineSeries()
    {
        _binder = new SeriesDataBinder(ReplacePoints, () => Data.Count, AddPoints);
        _binder.DataBindingUpdated += (_, args) => DataBindingUpdated?.Invoke(this, args);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ObservableLineSeries"/> class with a data source.
    /// </summary>
    /// <param name="itemsSource">Data source (classes or structs).</param>
    /// <param name="xPath">Property path for X values.</param>
    /// <param name="yPath">Property path for Y values.</param>
    public ObservableLineSeries(IEnumerable? itemsSource, string xPath, string yPath)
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
    /// Gets the data points for rendering.
    /// </summary>
    public IEnumerable<PointD> GetRenderPoints()
    {
        return Data;
    }

    /// <summary>
    /// Gets a human-readable summary of the series.
    /// </summary>
    public override string ToString()
    {
        var sourceType = _binder.ItemsSource?.GetType().Name ?? "null";
        return $"ObservableLineSeries: {Data.Count} points from {sourceType} (X: {XPath}, Y: {YPath})";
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
