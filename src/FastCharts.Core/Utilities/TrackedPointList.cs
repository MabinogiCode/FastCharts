using System;
using System.Collections;
using System.Collections.Generic;
using FastCharts.Core.Primitives;

namespace FastCharts.Core.Utilities;

/// <summary>
/// Thread-safe, mutation-tracking wrapper around a <see cref="PointD"/> list so direct edits via
/// <c>LineSeries.Data</c> automatically invalidate sort state, resampling/geometry caches and trigger host redraws.
/// </summary>
internal sealed class TrackedPointList : IList<PointD>, IReadOnlyList<PointD>
{
    private readonly IList<PointD> _inner;
    private readonly object _syncRoot;
    private readonly Action _onMutatedLocked;
    private readonly Action _notifyChanged;

    public TrackedPointList(IList<PointD> inner, object syncRoot, Action onMutatedLocked, Action notifyChanged)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _syncRoot = syncRoot ?? throw new ArgumentNullException(nameof(syncRoot));
        _onMutatedLocked = onMutatedLocked ?? throw new ArgumentNullException(nameof(onMutatedLocked));
        _notifyChanged = notifyChanged ?? throw new ArgumentNullException(nameof(notifyChanged));
    }

    public int Count => _inner.Count;

    public bool IsReadOnly => _inner.IsReadOnly;

    public PointD this[int index]
    {
        get => _inner[index];
        set
        {
            lock (_syncRoot)
            {
                _inner[index] = value;
                _onMutatedLocked();
            }

            _notifyChanged();
        }
    }

    public void Add(PointD item)
    {
        lock (_syncRoot)
        {
            _inner.Add(item);
            _onMutatedLocked();
        }

        _notifyChanged();
    }

    public void Clear()
    {
        lock (_syncRoot)
        {
            _inner.Clear();
            _onMutatedLocked();
        }

        _notifyChanged();
    }

    public bool Contains(PointD item)
    {
        return _inner.Contains(item);
    }

    public void CopyTo(PointD[] array, int arrayIndex)
    {
        _inner.CopyTo(array, arrayIndex);
    }

    public IEnumerator<PointD> GetEnumerator()
    {
        return _inner.GetEnumerator();
    }

    public int IndexOf(PointD item)
    {
        return _inner.IndexOf(item);
    }

    public void Insert(int index, PointD item)
    {
        lock (_syncRoot)
        {
            _inner.Insert(index, item);
            _onMutatedLocked();
        }

        _notifyChanged();
    }

    public bool Remove(PointD item)
    {
        bool removed;
        lock (_syncRoot)
        {
            removed = _inner.Remove(item);
            if (removed)
            {
                _onMutatedLocked();
            }
        }

        if (removed)
        {
            _notifyChanged();
        }

        return removed;
    }

    public void RemoveAt(int index)
    {
        lock (_syncRoot)
        {
            _inner.RemoveAt(index);
            _onMutatedLocked();
        }

        _notifyChanged();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return _inner.GetEnumerator();
    }
}
