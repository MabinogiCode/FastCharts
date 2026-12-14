using System;
using System.Collections;
using System.Collections.Generic;
using FastCharts.Core.Primitives;

namespace FastCharts.Core.Utilities;

/// <summary>
/// Dynamic circular buffer implementing <see cref="IList{T}"/> and <see cref="IReadOnlyList{T}"/>
/// with O(1) append and O(1) front removal (FIFO trimming) without shifting elements.
/// </summary>
internal sealed class PointRingBuffer : IList<PointD>, IReadOnlyList<PointD>
{
    private PointD[] _buffer;
    private int _head;
    private int _count;

    public PointRingBuffer(int initialCapacity = 1024)
    {
        var cap = initialCapacity < 16 ? 16 : initialCapacity;
        _buffer = new PointD[cap];
    }

    public int Count => _count;

    public bool IsReadOnly => false;

    public PointD this[int index]
    {
        get
        {
            if ((uint)index >= (uint)_count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _buffer[PhysicalIndex(index)];
        }
        set
        {
            if ((uint)index >= (uint)_count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            _buffer[PhysicalIndex(index)] = value;
        }
    }

    public void Add(PointD item)
    {
        EnsureCapacity(_count + 1);
        _buffer[PhysicalIndex(_count)] = item;
        _count++;
    }

    public void AddRange(IList<PointD> items)
    {
        if (items.Count == 0)
        {
            return;
        }

        EnsureCapacity(_count + items.Count);
        for (var i = 0; i < items.Count; i++)
        {
            _buffer[PhysicalIndex(_count)] = items[i];
            _count++;
        }
    }

    public void RemoveFirst(int count)
    {
        if (count <= 0)
        {
            return;
        }

        if (count >= _count)
        {
            _head = 0;
            _count = 0;
            return;
        }

        _head = (_head + count) % _buffer.Length;
        _count -= count;
    }

    public int RemoveWhereXLessThan(double cutoffX)
    {
        if (_count == 0)
        {
            return 0;
        }

        var write = 0;
        for (var read = 0; read < _count; read++)
        {
            var p = _buffer[PhysicalIndex(read)];
            if (double.IsNaN(p.X) || p.X >= cutoffX)
            {
                if (write != read)
                {
                    _buffer[PhysicalIndex(write)] = p;
                }

                write++;
            }
        }

        var removed = _count - write;
        _count = write;
        if (_count == 0)
        {
            _head = 0;
        }

        return removed;
    }

    public void Clear()
    {
        _head = 0;
        _count = 0;
    }

    public bool Contains(PointD item)
    {
        return IndexOf(item) >= 0;
    }

    public int IndexOf(PointD item)
    {
        for (var i = 0; i < _count; i++)
        {
            if (_buffer[PhysicalIndex(i)].Equals(item))
            {
                return i;
            }
        }

        return -1;
    }

    public void CopyTo(PointD[] array, int arrayIndex)
    {
        if (array == null)
        {
            throw new ArgumentNullException(nameof(array));
        }

        for (var i = 0; i < _count; i++)
        {
            array[arrayIndex + i] = _buffer[PhysicalIndex(i)];
        }
    }

    public void Insert(int index, PointD item)
    {
        if ((uint)index > (uint)_count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        if (index == _count)
        {
            Add(item);
            return;
        }

        EnsureCapacity(_count + 1);
        for (var i = _count; i > index; i--)
        {
            _buffer[PhysicalIndex(i)] = _buffer[PhysicalIndex(i - 1)];
        }

        _buffer[PhysicalIndex(index)] = item;
        _count++;
    }

    public bool Remove(PointD item)
    {
        var idx = IndexOf(item);
        if (idx < 0)
        {
            return false;
        }

        RemoveAt(idx);
        return true;
    }

    public void RemoveAt(int index)
    {
        if ((uint)index >= (uint)_count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        if (index == 0)
        {
            RemoveFirst(1);
            return;
        }

        for (var i = index; i < _count - 1; i++)
        {
            _buffer[PhysicalIndex(i)] = _buffer[PhysicalIndex(i + 1)];
        }

        _count--;
    }

    public IEnumerator<PointD> GetEnumerator()
    {
        for (var i = 0; i < _count; i++)
        {
            yield return _buffer[PhysicalIndex(i)];
        }
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    private int PhysicalIndex(int logicalIndex)
    {
        var raw = _head + logicalIndex;
        return raw >= _buffer.Length ? raw - _buffer.Length : raw;
    }

    private void EnsureCapacity(int required)
    {
        if (required <= _buffer.Length)
        {
            return;
        }

        var newCap = _buffer.Length * 2;
        if (newCap < required)
        {
            newCap = required;
        }

        var newBuffer = new PointD[newCap];
        if (_count > 0)
        {
            var firstPart = Math.Min(_count, _buffer.Length - _head);
            Array.Copy(_buffer, _head, newBuffer, 0, firstPart);
            if (firstPart < _count)
            {
                Array.Copy(_buffer, 0, newBuffer, firstPart, _count - firstPart);
            }
        }

        _buffer = newBuffer;
        _head = 0;
    }
}
