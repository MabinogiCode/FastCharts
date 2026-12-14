using System;
using System.ComponentModel;
using FastCharts.Core.Axes;

namespace FastCharts.Core.Interactivity;

/// <summary>
/// Tracks one linked chart: follows its current X axis, including axis replacement,
/// and automatically unlinks when the chart is disposed.
/// </summary>
internal sealed class ChartLinkEntry : IDisposable
{
    private readonly ChartLinkGroup _group;
    private readonly WeakReference<ChartModel> _modelRef;
    private AxisBase? _currentAxis;
    private bool _disposed;

    public ChartLinkEntry(ChartLinkGroup group, ChartModel model)
    {
        _group = group;
        _modelRef = new WeakReference<ChartModel>(model);
        AttachAxis(model.XAxis as AxisBase);
        model.PropertyChanged += OnModelPropertyChanged;
        model.Disposing += OnModelDisposing;
    }

    public bool TryGetModel(out ChartModel? model)
    {
        return _modelRef.TryGetTarget(out model);
    }

    public AxisBase? CurrentAxis => _currentAxis;

    private void AttachAxis(AxisBase? axis)
    {
        if (_currentAxis != null)
        {
            _currentAxis.VisibleRangeChanged -= OnRangeChanged;
        }

        _currentAxis = axis;
        if (_currentAxis != null)
        {
            _currentAxis.VisibleRangeChanged += OnRangeChanged;
        }
    }

    private void OnRangeChanged(object? sender, EventArgs e)
    {
        if (_disposed || _currentAxis == null)
        {
            return;
        }

        if (_modelRef.TryGetTarget(out var model))
        {
            _group.OnAxisRangeChanged(model, _currentAxis);
        }
        else
        {
            Dispose();
        }
    }

    private void OnModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_disposed || e.PropertyName != nameof(ChartModel.XAxis))
        {
            return;
        }

        if (_modelRef.TryGetTarget(out var model))
        {
            AttachAxis(model.XAxis as AxisBase);
        }
    }

    private void OnModelDisposing(object? sender, EventArgs e)
    {
        _group.OnEntryModelDisposed(this);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        AttachAxis(null);

        if (_modelRef.TryGetTarget(out var model))
        {
            model.PropertyChanged -= OnModelPropertyChanged;
            model.Disposing -= OnModelDisposing;
        }
    }
}
