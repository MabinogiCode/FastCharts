using System.Collections.Generic;

namespace FastCharts.Core.DataBinding;

/// <summary>
/// Strongly typed interface for series that support observable data binding.
/// </summary>
public interface IObservableSeries<T> : IObservableSeries
{
    /// <summary>
    /// Gets or sets the strongly typed source collection for data binding.
    /// Supports <see cref="System.Collections.Specialized.INotifyCollectionChanged"/> for automatic updates.
    /// </summary>
    new IEnumerable<T>? ItemsSource { get; set; }
}