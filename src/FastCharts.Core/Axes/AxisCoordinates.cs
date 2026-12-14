using System;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Helpers;
using FastCharts.Core.Primitives;
using FastCharts.Core.Utilities;

namespace FastCharts.Core.Axes;

/// <summary>
/// Maps data values to normalized axis positions (0 = range minimum, 1 = range maximum) and back,
/// delegating to <see cref="AxisBase"/> overrides so linear, logarithmic and custom non-linear axes
/// are honored uniformly across renderers and interaction behaviors.
/// </summary>
public static class AxisCoordinates
{
    /// <summary>
    /// Smallest value considered positive on a logarithmic axis; non-positive values are clamped to it.
    /// </summary>
    public const double MinLogValue = LogarithmicAxis.MinPositiveValue;

    /// <summary>
    /// Returns true when the axis maps values logarithmically, along with its logarithm base.
    /// </summary>
    public static bool IsLogarithmic(IAxis<double> axis, out double logBase)
    {
        if (axis is LogarithmicAxis logarithmic)
        {
            logBase = logarithmic.LogBase;
            return true;
        }

        logBase = 0;
        return false;
    }

    /// <summary>
    /// Returns true when the axis maps data values linearly to normalized coordinates.
    /// </summary>
    public static bool IsLinear(IAxis<double> axis)
    {
        return axis is not AxisBase ab || ab.IsLinear;
    }

    /// <summary>
    /// Returns true when the axis is inverted.
    /// </summary>
    public static bool IsInverted(IAxis<double> axis)
    {
        return axis is AxisBase ab && ab.IsInverted;
    }

    /// <summary>
    /// Normalized position of <paramref name="value"/> within the axis' visible range.
    /// </summary>
    public static double ToNormalized(IAxis<double> axis, double value)
    {
        if (axis == null)
        {
            throw new ArgumentNullException(nameof(axis));
        }

        return ToNormalized(axis, axis.VisibleRange, value);
    }

    /// <summary>
    /// Normalized position of <paramref name="value"/> within <paramref name="range"/>,
    /// using the axis' transform. Values outside the range map outside [0, 1]; NaN stays NaN.
    /// </summary>
    public static double ToNormalized(IAxis<double> axis, FRange range, double value)
    {
        if (axis == null)
        {
            throw new ArgumentNullException(nameof(axis));
        }

        if (axis is AxisBase axisBase)
        {
            return axisBase.ToNormalized(range, value);
        }

        if (double.IsNaN(value))
        {
            return double.NaN;
        }

        var span = range.Max - range.Min;
        if (double.IsInfinity(span) && ValidationHelper.IsFinite(range.Min) && ValidationHelper.IsFinite(range.Max))
        {
            var halfSpan = (range.Max / 2.0) - (range.Min / 2.0);
            return DoubleUtils.IsZero(halfSpan, 0.0) ? 0.0 : ((value / 2.0) - (range.Min / 2.0)) / halfSpan;
        }

        if (DoubleUtils.IsZero(span, 0.0) || double.IsNaN(span))
        {
            return 0.0;
        }

        return (value - range.Min) / span;
    }

    /// <summary>
    /// Data value at normalized position <paramref name="t"/> of the axis' visible range.
    /// </summary>
    public static double FromNormalized(IAxis<double> axis, double t)
    {
        if (axis == null)
        {
            throw new ArgumentNullException(nameof(axis));
        }

        return FromNormalized(axis, axis.VisibleRange, t);
    }

    /// <summary>
    /// Data value at normalized position <paramref name="t"/> of <paramref name="range"/>,
    /// using the axis' transform.
    /// </summary>
    public static double FromNormalized(IAxis<double> axis, FRange range, double t)
    {
        if (axis == null)
        {
            throw new ArgumentNullException(nameof(axis));
        }

        if (axis is AxisBase axisBase)
        {
            return axisBase.FromNormalized(range, t);
        }

        if (double.IsNaN(t))
        {
            return double.NaN;
        }

        var span = range.Max - range.Min;
        if (double.IsInfinity(span) && ValidationHelper.IsFinite(range.Min) && ValidationHelper.IsFinite(range.Max))
        {
            return 2.0 * ((range.Min / 2.0) + (t * ((range.Max / 2.0) - (range.Min / 2.0))));
        }

        return range.Min + (t * span);
    }

    /// <summary>
    /// Range covering the normalized interval [<paramref name="t0"/>, <paramref name="t1"/>]
    /// of <paramref name="range"/>.
    /// </summary>
    public static FRange SubRange(IAxis<double> axis, FRange range, double t0, double t1)
    {
        var a = FromNormalized(axis, range, t0);
        var b = FromNormalized(axis, range, t1);
        return a <= b ? new FRange(a, b) : new FRange(b, a);
    }

    /// <summary>
    /// Applies to <paramref name="follower"/> the same relative zoom/pan that moved
    /// <paramref name="leader"/> from <paramref name="oldLeaderRange"/> to <paramref name="newLeaderRange"/>.
    /// </summary>
    public static void FollowRelative(IAxis<double> leader, FRange oldLeaderRange, FRange newLeaderRange, IAxis<double> follower)
    {
        if (leader == null || follower == null)
        {
            return;
        }

        if (!ValidationHelper.IsValidRange(oldLeaderRange))
        {
            return;
        }

        var t0 = ToNormalized(leader, oldLeaderRange, newLeaderRange.Min);
        var t1 = ToNormalized(leader, oldLeaderRange, newLeaderRange.Max);
        if (!ValidationHelper.IsFinite(t0) || !ValidationHelper.IsFinite(t1))
        {
            return;
        }

        if (IsInverted(leader) != IsInverted(follower))
        {
            (t0, t1) = (1.0 - t0, 1.0 - t1);
        }

        var followerRange = follower.VisibleRange;
        if (!ValidationHelper.IsValidRange(followerRange))
        {
            return;
        }

        follower.VisibleRange = SubRange(follower, followerRange, t0, t1);
    }
}
