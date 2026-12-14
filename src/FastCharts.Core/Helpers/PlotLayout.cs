using System;
using FastCharts.Core.Axes;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;

namespace FastCharts.Core.Helpers;

/// <summary>
/// Single place computing where the plot sits inside a chart surface. Renderers and
/// interaction behaviors use it so hit-testing, zoom anchors and crosshair align with drawing.
/// </summary>
public static class PlotLayout
{
    /// <summary>
    /// Minimum right margin reserved for secondary Y axis labels.
    /// </summary>
    public const double SecondaryAxisMinRightMargin = 48.0;

    /// <summary>
    /// Width reserved on the right of the plot for the color bar and its labels.
    /// </summary>
    public const double ColorBarReservedWidth = 70.0;

    /// <summary>
    /// Height reserved at the top of the chart when <see cref="ChartModel.ShowTitle"/> is enabled.
    /// </summary>
    public const double TitleReservedHeight = 26.0;

    /// <summary>
    /// Extra margin reserved on an axis edge when <see cref="AxisBase.Title"/> is non-empty.
    /// </summary>
    public const double AxisTitleReservedSpace = 18.0;

    /// <summary>
    /// Right margin actually used, widened when a secondary Y axis needs room for its labels.
    /// </summary>
    public static double EffectiveRightMargin(double baseMargin, bool hasSecondaryYAxis)
    {
        return hasSecondaryYAxis ? Math.Max(baseMargin, SecondaryAxisMinRightMargin) : baseMargin;
    }

    /// <summary>
    /// Horizontal offset from <c>PlotArea.Right</c> to the left edge of the color bar,
    /// leaving room for secondary Y axis labels when both are shown.
    /// </summary>
    public static double ColorBarLeftOffset(ChartModel model)
    {
        if (model == null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        var secondaryTitleExtra = HasAxisTitle(model.YAxisSecondary) ? AxisTitleReservedSpace : 0.0;
        return model.YAxisSecondary != null ? SecondaryAxisMinRightMargin + secondaryTitleExtra + 8.0 : 14.0;
    }

    /// <summary>
    /// Plot rectangle for the given margins and surface size.
    /// </summary>
    public static PlotArea Compute(Margins margins, bool hasSecondaryYAxis, double surfaceWidth, double surfaceHeight)
    {
        var right = EffectiveRightMargin(margins.Right, hasSecondaryYAxis);
        return new PlotArea(
            margins.Left,
            margins.Top,
            surfaceWidth - (margins.Left + right),
            surfaceHeight - (margins.Top + margins.Bottom));
    }

    /// <summary>
    /// Plot rectangle of <paramref name="model"/> on a surface of the given size.
    /// </summary>
    public static PlotArea Compute(ChartModel model, double surfaceWidth, double surfaceHeight)
    {
        if (model == null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        var margins = model.PlotMargins;
        var extraTop = HasVisibleTitle(model) ? TitleReservedHeight : 0.0;
        var extraLeft = HasAxisTitle(model.YAxis) ? AxisTitleReservedSpace : 0.0;
        var extraBottom = HasAxisTitle(model.XAxis) ? AxisTitleReservedSpace : 0.0;
        var extraRight = HasAxisTitle(model.YAxisSecondary) ? AxisTitleReservedSpace : 0.0;
        var baseRight = EffectiveRightMargin(margins.Right, model.YAxisSecondary != null) + extraRight;
        var effectiveMargins = new Margins(
            margins.Left + extraLeft,
            margins.Top + extraTop,
            baseRight,
            margins.Bottom + extraBottom);

        var area = Compute(effectiveMargins, hasSecondaryYAxis: false, surfaceWidth, surfaceHeight);
        if (!HasColorBar(model))
        {
            return area;
        }

        return new PlotArea(area.Left, area.Top, area.Width - ColorBarReservedWidth, area.Height);
    }

    /// <summary>
    /// True when the given axis has a non-empty <see cref="AxisBase.Title"/>.
    /// </summary>
    public static bool HasAxisTitle(Abstractions.IAxis<double>? axis)
    {
        return axis is AxisBase axisBase && !string.IsNullOrWhiteSpace(axisBase.Title);
    }

    /// <summary>
    /// True when the chart title should be drawn above the plot.
    /// </summary>
    public static bool HasVisibleTitle(ChartModel model)
    {
        if (model == null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        return model.ShowTitle && !string.IsNullOrWhiteSpace(model.Title);
    }

    /// <summary>
    /// True when a color bar is drawn: the color axis is visible and a visible heatmap is in the chart.
    /// </summary>
    public static bool HasColorBar(ChartModel model)
    {
        if (model == null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        if (!model.ColorAxis.IsVisible)
        {
            return false;
        }

        foreach (var s in model.Series)
        {
            if (s is HeatmapSeries && s.IsVisible)
            {
                return true;
            }
        }

        return false;
    }
}
