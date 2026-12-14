using System;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Helpers;
using FastCharts.Core.Primitives;
using FastCharts.Core.Utilities;

namespace FastCharts.Core.Axes;

/// <summary>
/// Extension methods for <see cref="IAxis{T}"/>.
/// </summary>
public static class AxisExtensions
{
    /// <summary>
    /// Sets the visible range of the axis; ignores null axes and non-finite bounds.
    /// </summary>
    public static void SetVisibleRange(this IAxis<double> axis, double min, double max)
    {
        if (axis == null || !ValidationHelper.IsFinite(min) || !ValidationHelper.IsFinite(max))
        {
            return;
        }

        if (axis is AxisBase axisBase)
        {
            axisBase.SetVisibleRange(min, max);
            return;
        }

        if (min > max)
        {
            (min, max) = (max, min);
        }

        if (Math.Abs(min - max) < double.Epsilon)
        {
            var eps = DoubleUtils.IsZero(min) ? 1e-6 : Math.Abs(min) * 1e-6;
            min -= eps;
            max += eps;
        }

        axis.VisibleRange = new FRange(min, max);
    }
}
