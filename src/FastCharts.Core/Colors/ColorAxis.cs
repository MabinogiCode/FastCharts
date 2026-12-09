using System;
using FastCharts.Core.Primitives;

namespace FastCharts.Core.Colors
{
    /// <summary>
    /// Maps data values to colors for heatmaps: a value range, a gradient and the legend ("color bar") settings.
    /// With <see cref="AutoRange"/> (the default) the range follows the data of the heatmaps added to the chart.
    /// </summary>
    public sealed class ColorAxis
    {
        private FRange _range = new FRange(0, 1);

        /// <summary>
        /// Gets or sets the gradient used to color values. Defaults to <see cref="ColorGradients.Viridis"/>.
        /// </summary>
        public ColorGradient Gradient { get; set; } = ColorGradients.Viridis;

        /// <summary>
        /// Gets or sets the color range. Setting it turns <see cref="AutoRange"/> off.
        /// </summary>
        public FRange Range
        {
            get => _range;
            set
            {
                _range = value;
                AutoRange = false;
            }
        }

        /// <summary>
        /// Gets or sets whether the range follows the heatmap data (true by default).
        /// </summary>
        public bool AutoRange { get; set; } = true;

        /// <summary>
        /// Gets or sets whether the color bar is drawn next to the plot when a heatmap is shown.
        /// </summary>
        public bool IsVisible { get; set; } = true;

        /// <summary>
        /// Gets or sets the optional title drawn above the color bar.
        /// </summary>
        public string? Title { get; set; }

        /// <summary>
        /// Gets or sets the color of cells without a value (NaN). Defaults to transparent.
        /// </summary>
        public ColorRgba NoDataColor { get; set; } = new ColorRgba(0, 0, 0, 0);

        /// <summary>
        /// Sets the range from data without turning <see cref="AutoRange"/> off. Ignored when AutoRange is off.
        /// </summary>
        /// <param name="min">Smallest data value.</param>
        /// <param name="max">Largest data value.</param>
        public void FitTo(double min, double max)
        {
            if (!AutoRange || double.IsNaN(min) || double.IsNaN(max) || double.IsInfinity(min) || double.IsInfinity(max))
            {
                return;
            }

            _range = max > min ? new FRange(min, max) : new FRange(min - 0.5, min + 0.5);
        }

        /// <summary>
        /// Position of <paramref name="value"/> in the range, clamped to [0, 1]; NaN stays NaN.
        /// </summary>
        /// <param name="value">Data value.</param>
        public double Normalize(double value)
        {
            if (double.IsNaN(value))
            {
                return double.NaN;
            }

            var size = _range.Size;
            if (size <= 0)
            {
                return 0;
            }

            return Math.Min(1.0, Math.Max(0.0, (value - _range.Min) / size));
        }

        /// <summary>
        /// Color of <paramref name="value"/>: <see cref="NoDataColor"/> for NaN, otherwise the gradient color.
        /// </summary>
        /// <param name="value">Data value.</param>
        public ColorRgba GetColor(double value)
        {
            var t = Normalize(value);
            return double.IsNaN(t) ? NoDataColor : Gradient.GetColor(t);
        }
    }
}
