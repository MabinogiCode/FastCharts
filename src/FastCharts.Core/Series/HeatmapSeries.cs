using System;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Primitives;

namespace FastCharts.Core.Series
{
    /// <summary>
    /// Heatmap: a uniform grid of values drawn as colored cells over a rectangle of the plot.
    /// Colors come from the chart's <see cref="ChartModel.ColorAxis"/>. NaN cells are left empty.
    /// </summary>
    public sealed class HeatmapSeries : SeriesBase, ISeriesRangeProvider
    {
        private readonly double[] _values;

        /// <summary>
        /// Initializes a heatmap from row-major <paramref name="values"/> (row 0 is the lowest Y).
        /// The values are copied.
        /// </summary>
        /// <param name="values">Cell values, <paramref name="columns"/> x <paramref name="rows"/> items, row after row.</param>
        /// <param name="columns">Number of columns (X direction), at least 1.</param>
        /// <param name="rows">Number of rows (Y direction), at least 1.</param>
        /// <param name="xMin">X coordinate of the left edge of the grid.</param>
        /// <param name="xMax">X coordinate of the right edge of the grid.</param>
        /// <param name="yMin">Y coordinate of the bottom edge of the grid.</param>
        /// <param name="yMax">Y coordinate of the top edge of the grid.</param>
        public HeatmapSeries(double[] values, int columns, int rows, double xMin, double xMax, double yMin, double yMax)
        {
            if (values == null)
            {
                throw new ArgumentNullException(nameof(values));
            }

            if (columns < 1 || rows < 1)
            {
                throw new ArgumentException("The grid needs at least one row and one column.");
            }

            if ((long)values.Length != (long)columns * rows)
            {
                throw new ArgumentException("The number of values must equal columns x rows.", nameof(values));
            }

            if (!IsValidExtent(xMin, xMax) || !IsValidExtent(yMin, yMax))
            {
                throw new ArgumentException("The grid extent must be finite with a positive width and height.");
            }

            Columns = columns;
            Rows = rows;
            XMin = xMin;
            XMax = xMax;
            YMin = yMin;
            YMax = yMax;
            _values = (double[])values.Clone();
        }

        private static bool IsValidExtent(double min, double max)
        {
            return !double.IsNaN(min) && !double.IsNaN(max) && !double.IsInfinity(min) && !double.IsInfinity(max) && max > min;
        }

        /// <summary>
        /// Gets the number of rows (Y direction).
        /// </summary>
        public int Rows { get; }

        /// <summary>
        /// Gets the number of columns (X direction).
        /// </summary>
        public int Columns { get; }

        /// <summary>
        /// Gets the X coordinate of the left edge of the grid.
        /// </summary>
        public double XMin { get; }

        /// <summary>
        /// Gets the X coordinate of the right edge of the grid.
        /// </summary>
        public double XMax { get; }

        /// <summary>
        /// Gets the Y coordinate of the bottom edge of the grid.
        /// </summary>
        public double YMin { get; }

        /// <summary>
        /// Gets the Y coordinate of the top edge of the grid.
        /// </summary>
        public double YMax { get; }

        /// <summary>
        /// Gets a counter bumped each time the cell values change; renderers use it to cache the grid image.
        /// </summary>
        public int DataVersion { get; private set; }

        /// <inheritdoc />
        public override bool IsEmpty => false;

        /// <summary>
        /// Gets the value of a cell. Call it under <see cref="SeriesBase.SyncRoot"/> when the grid may be replaced from another thread.
        /// </summary>
        /// <param name="row">Row, 0 = lowest Y.</param>
        /// <param name="column">Column, 0 = lowest X.</param>
        public double GetValue(int row, int column)
        {
            if (row < 0 || row >= Rows)
            {
                throw new ArgumentOutOfRangeException(nameof(row));
            }

            if (column < 0 || column >= Columns)
            {
                throw new ArgumentOutOfRangeException(nameof(column));
            }

            return _values[(row * Columns) + column];
        }

        /// <summary>
        /// Replaces every cell value; the grid keeps its dimensions. Raises <see cref="SeriesBase.Changed"/>.
        /// </summary>
        /// <param name="values">New row-major values, same count as the current grid.</param>
        public void SetValues(double[] values)
        {
            if (values == null)
            {
                throw new ArgumentNullException(nameof(values));
            }

            if (values.Length != _values.Length)
            {
                throw new ArgumentException("The new grid must have the same number of values.", nameof(values));
            }

            lock (SyncRoot)
            {
                Array.Copy(values, _values, values.Length);
                DataVersion++;
            }

            NotifyChanged();
        }

        /// <summary>
        /// Smallest and largest finite cell values; false when every cell is NaN or infinite.
        /// </summary>
        /// <param name="range">Value range when found.</param>
        public bool TryGetValueRange(out FRange range)
        {
            var min = double.PositiveInfinity;
            var max = double.NegativeInfinity;
            lock (SyncRoot)
            {
                for (var i = 0; i < _values.Length; i++)
                {
                    var v = _values[i];
                    if (double.IsNaN(v) || double.IsInfinity(v))
                    {
                        continue;
                    }

                    if (v < min)
                    {
                        min = v;
                    }

                    if (v > max)
                    {
                        max = v;
                    }
                }
            }

            if (min > max)
            {
                range = new FRange(0, 0);
                return false;
            }

            range = new FRange(min, max);
            return true;
        }

        /// <inheritdoc />
        public bool TryGetRanges(out FRange xRange, out FRange yRange)
        {
            xRange = new FRange(XMin, XMax);
            yRange = new FRange(YMin, YMax);
            return true;
        }
    }
}
