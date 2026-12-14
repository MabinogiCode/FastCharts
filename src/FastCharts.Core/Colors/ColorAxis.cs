using System;
using FastCharts.Core.Helpers;
using FastCharts.Core.Primitives;

namespace FastCharts.Core.Colors;

/// <summary>
/// Maps data values to colors for heatmaps: a value range, a gradient and the legend ("color bar") settings.
/// With <see cref="AutoRange"/> (the default) the range follows the data of the heatmaps added to the chart.
/// </summary>
public sealed class ColorAxis
{
    private FRange _range = new FRange(0, 1);
    private ColorGradient _gradient = ColorGradients.Viridis;
    private bool _autoRange = true;
    private bool _isVisible = true;
    private string? _title;
    private ColorRgba _noDataColor = new ColorRgba(0, 0, 0, 0);

    /// <summary>
    /// Raised when a visual or range configuration property of this color axis changes.
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>
    /// Gets or sets the gradient used to color values. Defaults to <see cref="ColorGradients.Viridis"/>.
    /// </summary>
    public ColorGradient Gradient
    {
        get => _gradient;
        set
        {
            var next = value ?? throw new ArgumentNullException(nameof(value));
            if (ReferenceEquals(_gradient, next))
            {
                return;
            }

            _gradient = next;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Gets or sets the color range. Setting it turns <see cref="AutoRange"/> off.
    /// </summary>
    public FRange Range
    {
        get => _range;
        set
        {
            _range = value;
            _autoRange = false;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Gets or sets whether the range follows the heatmap data (true by default).
    /// </summary>
    public bool AutoRange
    {
        get => _autoRange;
        set
        {
            if (_autoRange == value)
            {
                return;
            }

            _autoRange = value;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Gets or sets whether the color bar is drawn next to the plot when a heatmap is shown.
    /// </summary>
    public bool IsVisible
    {
        get => _isVisible;
        set
        {
            if (_isVisible == value)
            {
                return;
            }

            _isVisible = value;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Gets or sets the optional title drawn above the color bar.
    /// </summary>
    public string? Title
    {
        get => _title;
        set
        {
            if (_title == value)
            {
                return;
            }

            _title = value;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Gets or sets the color of cells without a value (NaN). Defaults to transparent.
    /// </summary>
    public ColorRgba NoDataColor
    {
        get => _noDataColor;
        set
        {
            if (_noDataColor == value)
            {
                return;
            }

            _noDataColor = value;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Sets the range from data without turning <see cref="AutoRange"/> off. Ignored when AutoRange is off.
    /// </summary>
    /// <param name="min">Smallest data value.</param>
    /// <param name="max">Largest data value.</param>
    public void FitTo(double min, double max)
    {
        if (!AutoRange || !ValidationHelper.IsFinite(min) || !ValidationHelper.IsFinite(max))
        {
            return;
        }

        if (max > min)
        {
            _range = new FRange(min, max);
        }
        else
        {
            var pad = Math.Max(0.5, Math.Abs(min) * 1e-6);
            _range = new FRange(min - pad, min + pad);
        }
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

        if (!ValidationHelper.IsFinite(_range.Min) || !ValidationHelper.IsFinite(_range.Max))
        {
            return 0;
        }

        var size = _range.Size;
        if (double.IsInfinity(size))
        {
            var halfSpan = (_range.Max / 2.0) - (_range.Min / 2.0);
            if (halfSpan <= 0 || double.IsNaN(halfSpan))
            {
                return 0;
            }

            if (double.IsNegativeInfinity(value))
            {
                return 0;
            }

            if (double.IsPositiveInfinity(value))
            {
                return 1;
            }

            return Math.Min(1.0, Math.Max(0.0, ((value / 2.0) - (_range.Min / 2.0)) / halfSpan));
        }

        if (size <= 0 || double.IsNaN(size))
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
