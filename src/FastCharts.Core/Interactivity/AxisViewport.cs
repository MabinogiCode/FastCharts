using System;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Axes;
using FastCharts.Core.Helpers;
using FastCharts.Core.Primitives;

namespace FastCharts.Core.Interactivity;

/// <summary>
/// Viewport backed by the chart axes: the axes' <c>VisibleRange</c> is the single source of truth.
/// </summary>
internal sealed class AxisViewport : IViewport
{
    private readonly Func<IAxis<double>> _xAxis;
    private readonly Func<IAxis<double>> _yAxis;
    private readonly Func<IAxis<double>?> _yAxisSecondary;

    public AxisViewport(Func<IAxis<double>> xAxis, Func<IAxis<double>> yAxis, Func<IAxis<double>?> yAxisSecondary)
    {
        _xAxis = xAxis ?? throw new ArgumentNullException(nameof(xAxis));
        _yAxis = yAxis ?? throw new ArgumentNullException(nameof(yAxis));
        _yAxisSecondary = yAxisSecondary ?? throw new ArgumentNullException(nameof(yAxisSecondary));
    }

    public FRange X => _xAxis().VisibleRange;

    public FRange Y => _yAxis().VisibleRange;

    public void SetVisible(FRange x, FRange y)
    {
        var xAxis = _xAxis();
        var yAxis = _yAxis();
        var oldY = yAxis.VisibleRange;

        if (IsAcceptableVisibleRange(xAxis, x))
        {
            xAxis.VisibleRange = x;
        }

        if (IsAcceptableVisibleRange(yAxis, y))
        {
            yAxis.VisibleRange = y;

            var secondary = _yAxisSecondary();
            if (secondary != null)
            {
                AxisCoordinates.FollowRelative(yAxis, oldY, y, secondary);
            }
        }
    }

    /// <summary>
    /// Zooms around a data-space pivot. <paramref name="scaleX"/>/<paramref name="scaleY"/> greater than 1
    /// zoom in. Computed in normalized axis space so logarithmic and custom axes zoom uniformly.
    /// Rejects extreme zoom steps that would overflow or collapse the range to zero width.
    /// </summary>
    public void Zoom(double scaleX, double scaleY, PointD pivotData)
    {
        if (!ValidationHelper.IsValidZoomFactor(scaleX))
        {
            throw new ArgumentOutOfRangeException(nameof(scaleX), scaleX, "Zoom scale X must be finite and positive.");
        }

        if (!ValidationHelper.IsValidZoomFactor(scaleY))
        {
            throw new ArgumentOutOfRangeException(nameof(scaleY), scaleY, "Zoom scale Y must be finite and positive.");
        }

        if (!ValidationHelper.AreValidCoordinates(pivotData.X, pivotData.Y))
        {
            throw new ArgumentOutOfRangeException(nameof(pivotData), "Zoom pivot coordinates must be finite.");
        }

        var xAxis = _xAxis();
        var yAxis = _yAxis();
        var newX = TryZoomRange(xAxis, scaleX, pivotData.X, out var zoomedX) ? zoomedX : xAxis.VisibleRange;
        var newY = TryZoomRange(yAxis, scaleY, pivotData.Y, out var zoomedY) ? zoomedY : yAxis.VisibleRange;
        SetVisible(newX, newY);
    }

    /// <summary>
    /// Shifts both visible ranges by the given data-space deltas.
    /// </summary>
    public void Pan(double dxData, double dyData)
    {
        if (!ValidationHelper.AreValidCoordinates(dxData, dyData))
        {
            throw new ArgumentOutOfRangeException(nameof(dxData), "Pan deltas must be finite.");
        }

        var xAxis = _xAxis();
        var yAxis = _yAxis();
        var x = xAxis.VisibleRange;
        var y = yAxis.VisibleRange;
        var newX = new FRange(x.Min + dxData, x.Max + dxData);
        var newY = new FRange(y.Min + dyData, y.Max + dyData);
        SetVisible(
            IsValidZoomOrPanRange(xAxis, newX) ? newX : x,
            IsValidZoomOrPanRange(yAxis, newY) ? newY : y);
    }

    private static bool TryZoomRange(IAxis<double> axis, double scale, double pivot, out FRange result)
    {
        var range = axis.VisibleRange;
        if (!IsValidZoomOrPanRange(axis, range))
        {
            result = range;
            return false;
        }

        var p = AxisCoordinates.ToNormalized(axis, range, pivot);
        if (!ValidationHelper.IsFinite(p))
        {
            p = 0.5;
        }

        var candidate = AxisCoordinates.SubRange(axis, range, p - (p / scale), p + ((1.0 - p) / scale));
        if (!IsValidZoomOrPanRange(axis, candidate))
        {
            result = range;
            return false;
        }

        result = candidate;
        return true;
    }

    private static bool IsAcceptableVisibleRange(IAxis<double> axis, FRange range)
    {
        if (!ValidationHelper.IsFinite(range.Min) || !ValidationHelper.IsFinite(range.Max) || range.Min > range.Max)
        {
            return false;
        }

        if (axis is LogarithmicAxis)
        {
            return range.Min >= LogarithmicAxis.MinPositiveValue && range.Max > range.Min;
        }

        return true;
    }

    private static bool IsValidZoomOrPanRange(IAxis<double> axis, FRange range)
    {
        if (!ValidationHelper.IsValidRange(range))
        {
            return false;
        }

        if (axis is LogarithmicAxis)
        {
            if (range.Min < LogarithmicAxis.MinPositiveValue || range.Max <= range.Min)
            {
                return false;
            }

            // Guard against collapsing to sub-precision log span where further zoom gets stuck
            var logSpan = Math.Log(range.Max) - Math.Log(range.Min);
            if (!ValidationHelper.IsFinite(logSpan) || logSpan <= 1e-12)
            {
                return false;
            }
        }
        else
        {
            // Guard against collapsing to machine-epsilon span where zoom-out can no longer recover
            var maxMag = Math.Max(Math.Abs(range.Min), Math.Abs(range.Max));
            var minAllowedSpan = Math.Max(1e-300, maxMag * 1e-12);
            if (range.Max - range.Min <= minAllowedSpan)
            {
                return false;
            }
        }

        return true;
    }
}
