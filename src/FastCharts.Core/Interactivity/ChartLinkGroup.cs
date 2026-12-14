using System;
using System.Collections.Generic;
using FastCharts.Core.Axes;
using FastCharts.Core.Primitives;

namespace FastCharts.Core.Interactivity;

/// <summary>
/// Synchronizes the visible X range across several charts.
/// Holds weak references to linked models and automatically unlinks models when they are disposed.
/// </summary>
public sealed class ChartLinkGroup : IDisposable
{
    private readonly List<ChartLinkEntry> _entries = new List<ChartLinkEntry>();
    private bool _updating;
    private bool _disposed;

    /// <summary>
    /// Number of currently linked charts.
    /// </summary>
    public int Count
    {
        get
        {
            PruneDeadEntries();
            return _entries.Count;
        }
    }

    /// <summary>
    /// Adds a chart to the group. Its X axis immediately adopts the group's
    /// current visible range (from the first chart added, if any).
    /// </summary>
    public void Add(ChartModel model)
    {
        if (model == null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(ChartLinkGroup));
        }

        PruneDeadEntries();

        for (var i = 0; i < _entries.Count; i++)
        {
            if (_entries[i].TryGetModel(out var existing) && ReferenceEquals(existing, model))
            {
                return;
            }
        }

        var entry = new ChartLinkEntry(this, model);
        _entries.Add(entry);

        if (_entries.Count > 1 && _entries[0].TryGetModel(out var leader) && leader != null)
        {
            Propagate(leader, leader.XAxis.VisibleRange);
        }
    }

    /// <summary>
    /// Removes a chart from the group and stops synchronizing it.
    /// </summary>
    public bool Remove(ChartModel model)
    {
        for (var i = 0; i < _entries.Count; i++)
        {
            if (_entries[i].TryGetModel(out var existing) && ReferenceEquals(existing, model))
            {
                _entries[i].Dispose();
                _entries.RemoveAt(i);
                return true;
            }
        }

        return false;
    }

    internal void OnAxisRangeChanged(ChartModel source, AxisBase axis)
    {
        if (_updating || _disposed)
        {
            return;
        }

        Propagate(source, axis.VisibleRange);
    }

    internal void OnEntryModelDisposed(ChartLinkEntry entry)
    {
        entry.Dispose();
        _entries.Remove(entry);
    }

    private void Propagate(ChartModel source, FRange range)
    {
        _updating = true;
        try
        {
            // Iterate over a snapshot so re-entrant Add/Remove from handlers cannot corrupt the loop
            var snapshot = _entries.ToArray();
            for (var i = 0; i < snapshot.Length; i++)
            {
                if (!snapshot[i].TryGetModel(out var target) || target == null)
                {
                    continue;
                }

                if (!ReferenceEquals(target, source))
                {
                    target.XAxis.VisibleRange = range;
                }
            }
        }
        finally
        {
            _updating = false;
        }
    }

    private void PruneDeadEntries()
    {
        for (var i = _entries.Count - 1; i >= 0; i--)
        {
            if (!_entries[i].TryGetModel(out _))
            {
                _entries[i].Dispose();
                _entries.RemoveAt(i);
            }
        }
    }

    /// <summary>
    /// Unlinks all charts.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        for (var i = 0; i < _entries.Count; i++)
        {
            _entries[i].Dispose();
        }

        _entries.Clear();
    }
}
