using FastCharts.Core.Abstractions;
using FastCharts.Core.Axes;
using FastCharts.Core.Primitives;
using SkiaSharp;

namespace FastCharts.Rendering.Skia.Rendering;

/// <summary>
/// Centralized mapping between data space and pixel space honoring axis transforms and Skia float limits.
/// </summary>
internal static class PixelMapper
{
    private const double MaxSafePixel = 1e6;

    public static float X(double value, IAxis<double> axis, SKRect plotRect)
    {
        return X(value, axis, axis.VisibleRange, plotRect);
    }

    public static float X(double value, IAxis<double> axis, FRange range, SKRect plotRect)
    {
        var t = AxisCoordinates.ToNormalized(axis, range, value);
        if (double.IsNaN(t))
        {
            return float.NaN;
        }

        return ClampToSafeFloat(plotRect.Left + (t * plotRect.Width));
    }

    public static float Y(double value, IAxis<double> axis, SKRect plotRect)
    {
        return Y(value, axis, axis.VisibleRange, plotRect);
    }

    public static float Y(double value, IAxis<double> axis, FRange range, SKRect plotRect)
    {
        var t = AxisCoordinates.ToNormalized(axis, range, value);
        if (double.IsNaN(t))
        {
            return float.NaN;
        }

        return ClampToSafeFloat(plotRect.Bottom - (t * plotRect.Height));
    }

    public static double ToDataX(float px, IAxis<double> axis, SKRect plotRect)
    {
        return ToDataX(px, axis, axis.VisibleRange, plotRect);
    }

    public static double ToDataX(float px, IAxis<double> axis, FRange range, SKRect plotRect)
    {
        if (plotRect.Width <= 0f)
        {
            return range.Min;
        }

        var t = (px - plotRect.Left) / (double)plotRect.Width;
        return AxisCoordinates.FromNormalized(axis, range, t);
    }

    public static double ToDataY(float py, IAxis<double> axis, SKRect plotRect)
    {
        return ToDataY(py, axis, axis.VisibleRange, plotRect);
    }

    public static double ToDataY(float py, IAxis<double> axis, FRange range, SKRect plotRect)
    {
        if (plotRect.Height <= 0f)
        {
            return range.Min;
        }

        var t = (plotRect.Bottom - py) / (double)plotRect.Height;
        return AxisCoordinates.FromNormalized(axis, range, t);
    }

    public static bool IsFinite(float v)
    {
        return !float.IsNaN(v) && !float.IsInfinity(v);
    }

    public static bool IsFinite(SKPoint p)
    {
        return IsFinite(p.X) && IsFinite(p.Y);
    }

    private static float ClampToSafeFloat(double px)
    {
        if (double.IsNaN(px))
        {
            return float.NaN;
        }

        if (px > MaxSafePixel)
        {
            return (float)MaxSafePixel;
        }

        if (px < -MaxSafePixel)
        {
            return (float)-MaxSafePixel;
        }

        return (float)px;
    }
}
