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
        var yAxis = _yAxis();
        var oldY = yAxis.VisibleRange;

        _xAxis().VisibleRange = x;
        yAxis.VisibleRange = y;

        var secondary = _yAxisSecondary();
        if (secondary != null)
        {
            AxisCoordinates.FollowRelative(yAxis, oldY, y, secondary);
        }
    }

    /// <summary>
    /// Zooms around a data-space pivot. <paramref name="scaleX"/>/<paramref name="scaleY"/> greater than 1
    /// zoom in. Computed in normalized axis space so logarithmic and custom axes zoom uniformly.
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
        SetVisible(ZoomRange(xAxis, scaleX, pivotData.X), ZoomRange(yAxis, scaleY, pivotData.Y));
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

        var x = X;
        var y = Y;
        SetVisible(
            new FRange(x.Min + dxData, x.Max + dxData),
            new FRange(y.Min + dyData, y.Max + dyData));
    }

    private static FRange ZoomRange(IAxis<double> axis, double scale, double pivot)
    {
        var range = axis.VisibleRange;
        var p = AxisCoordinates.ToNormalized(axis, range, pivot);
        return AxisCoordinates.SubRange(axis, range, p - (p / scale), p + ((1 - p) / scale));
    }
}
