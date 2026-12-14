using System;
using System.Globalization;
using FastCharts.Core.Abstractions;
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
    private const double MaxAutoLabelMargin = 140.0;
    private const double ApproxCharWidthFactor = 0.58;
    private const double LabelHorizontalPadding = 8.0;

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
    /// Label band width reserved for the secondary Y axis (at least <see cref="SecondaryAxisMinRightMargin"/>
    /// when present, widening automatically for long tick labels).
    /// </summary>
    public static double SecondaryAxisLabelWidth(ChartModel model, double surfaceWidth = double.PositiveInfinity)
    {
        if (model == null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        if (model.YAxisSecondary == null)
        {
            return 0.0;
        }

        var baseMin = Math.Max(model.PlotMargins.Right, SecondaryAxisMinRightMargin);
        var estimated = EstimateAxisLabelMargin(model.YAxisSecondary, model.Theme);
        var cap = ValidationHelper.IsFinite(surfaceWidth) && surfaceWidth > 0
            ? Math.Max(baseMin, Math.Min(MaxAutoLabelMargin, surfaceWidth * 0.35))
            : MaxAutoLabelMargin;
        return Math.Max(baseMin, Math.Min(cap, estimated));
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
        return model.YAxisSecondary != null ? SecondaryAxisLabelWidth(model) + secondaryTitleExtra + 8.0 : 14.0;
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
    /// Automatically widens left/right margins when Y-axis tick labels exceed the base margin.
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

        var leftCap = Math.Max(margins.Left, Math.Min(MaxAutoLabelMargin, surfaceWidth * 0.35));
        var estimatedLeft = EstimateAxisLabelMargin(model.YAxis, model.Theme);
        var baseLeft = Math.Max(margins.Left, Math.Min(leftCap, estimatedLeft));

        var baseRight = model.YAxisSecondary != null
            ? SecondaryAxisLabelWidth(model, surfaceWidth) + extraRight
            : margins.Right + extraRight;

        var effectiveMargins = new Margins(
            baseLeft + extraLeft,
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

    private static double EstimateAxisLabelMargin(IAxis<double>? axis, ITheme? theme)
    {
        if (axis == null)
        {
            return 0.0;
        }

        var range = axis.VisibleRange;
        if (!ValidationHelper.IsValidRange(range))
        {
            return 0.0;
        }

        var maxChars = 0;
        maxChars = Math.Max(maxChars, MaxLineLength(FormatSample(axis, range, range.Min)));
        maxChars = Math.Max(maxChars, MaxLineLength(FormatSample(axis, range, range.Max)));
        var mid = AxisCoordinates.FromNormalized(axis, range, 0.5);
        if (ValidationHelper.IsFinite(mid))
        {
            maxChars = Math.Max(maxChars, MaxLineLength(FormatSample(axis, range, mid)));
        }

        if (axis.Ticker != null)
        {
            var span = range.Max - range.Min;
            var approxStep = ValidationHelper.IsFinite(span) && span > 0 ? span / 5.0 : 1.0;
            var ticks = axis.Ticker.GetTicks(range, approxStep);
            var limit = Math.Min(ticks.Count, 12);
            for (var i = 0; i < limit; i++)
            {
                var tick = ticks[i];
                if (tick >= range.Min && tick <= range.Max)
                {
                    maxChars = Math.Max(maxChars, MaxLineLength(FormatSample(axis, range, tick)));
                }
            }
        }

        if (maxChars == 0)
        {
            return 0.0;
        }

        var fontSize = theme != null && theme.LabelTextSize > 0 ? theme.LabelTextSize : 11.0;
        var tickLen = theme != null && theme.TickLength > 0 ? theme.TickLength : 5.0;
        return Math.Ceiling((maxChars * fontSize * ApproxCharWidthFactor) + tickLen + LabelHorizontalPadding);
    }

    private static string? FormatSample(IAxis<double> axis, FRange visibleRange, double value)
    {
        if (axis is AxisBase axisBase)
        {
            return axisBase.FormatValue(value, visibleRange);
        }

        return value.ToString(axis.LabelFormat ?? "G", CultureInfo.InvariantCulture);
    }

    private static int MaxLineLength(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return 0;
        }

        var max = 0;
        var current = 0;
        for (var i = 0; i < text!.Length; i++)
        {
            if (text[i] == '\n')
            {
                if (current > max)
                {
                    max = current;
                }

                current = 0;
            }
            else if (text[i] != '\r')
            {
                current++;
            }
        }

        return current > max ? current : max;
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
