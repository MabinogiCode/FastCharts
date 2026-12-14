using System;

namespace FastCharts.Core.Performance;

/// <summary>
/// Circular buffer for efficient fixed-capacity storage of recent values without allocations.
/// </summary>
internal sealed class CircularBuffer<T>
{
    private readonly T[] _buffer;
    private int _start;
    private int _size;
    private readonly int _capacity;

    public CircularBuffer(int capacity)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be positive.");
        }

        _capacity = capacity;
        _buffer = new T[capacity];
    }

    public void Add(T item)
    {
        var end = (_start + _size) % _capacity;
        _buffer[end] = item;

        if (_size == _capacity)
        {
            _start = (_start + 1) % _capacity;
        }
        else
        {
            _size++;
        }
    }

    public void Clear()
    {
        Array.Clear(_buffer, 0, _buffer.Length);
        _start = 0;
        _size = 0;
    }

    public int Count => _size;

    public T Latest => _size > 0 ? _buffer[(_start + _size - 1) % _capacity] : default!;

    public double Average()
    {
        if (_size == 0 || _buffer is not double[] doubles)
        {
            return 0.0;
        }

        double sum = 0;
        for (var i = 0; i < _size; i++)
        {
            var index = (_start + i) % _capacity;
            sum += doubles[index];
        }

        return sum / _size;
    }

    public double Maximum()
    {
        if (_size == 0 || _buffer is not double[] doubles)
        {
            return 0.0;
        }

        var max = double.NegativeInfinity;
        for (var i = 0; i < _size; i++)
        {
            var index = (_start + i) % _capacity;
            var value = doubles[index];
            if (value > max)
            {
                max = value;
            }
        }

        return max;
    }
}
