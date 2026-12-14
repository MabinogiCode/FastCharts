using System;
using System.Collections;

namespace FastCharts.Core.DataBinding;

/// <summary>
/// Non-generic interface for observable series supporting data binding to any <see cref="IEnumerable"/>
/// (including collections of reference types and value types / structs).
/// </summary>
public interface IObservableSeries
{
    /// <summary>
    /// Gets or sets the source collection for data binding.
    /// Supports <see cref="System.Collections.Specialized.INotifyCollectionChanged"/> for automatic updates.
    /// </summary>
    IEnumerable? ItemsSource { get; set; }

    /// <summary>
    /// Gets or sets the property path for X values (e.g., "Time", "Date.Ticks").
    /// </summary>
    string? XPath { get; set; }

    /// <summary>
    /// Gets or sets the property path for Y values (e.g., "Value", "Price.Close").
    /// </summary>
    string? YPath { get; set; }

    /// <summary>
    /// Gets or sets whether to automatically refresh when source data changes.
    /// </summary>
    bool AutoRefresh { get; set; }

    /// <summary>
    /// Gets or sets the refresh throttle interval to batch updates.
    /// </summary>
    TimeSpan RefreshThrottle { get; set; }

    /// <summary>
    /// Manually refreshes data from the source.
    /// </summary>
    void RefreshData();

    /// <summary>
    /// Event raised when data binding updates the series.
    /// </summary>
    event EventHandler<DataBindingUpdatedEventArgs>? DataBindingUpdated;
}