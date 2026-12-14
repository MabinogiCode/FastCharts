using System;
using System.Collections.Generic;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Helpers;
using FastCharts.Core.Primitives;

namespace FastCharts.Core.Axes.Ticks;

/// <summary>
/// Ticker implementation for categorical axes that generates ticks at category positions.
/// </summary>
public sealed class CategoryTicker : ITicker<double>
{
    private readonly IReadOnlyList<string> _categories;
    private readonly double _spacing;

    /// <summary>
    /// Initializes a new CategoryTicker with the given categories.
    /// </summary>
    /// <param name="categories">List of category labels.</param>
    /// <param name="spacing">Spacing between categories (default 1.0).</param>
    public CategoryTicker(IReadOnlyList<string>? categories, double spacing = 1.0)
    {
        _categories = categories ?? Array.Empty<string>();
        _spacing = ValidationHelper.IsFinite(spacing) ? Math.Max(spacing, 0.1) : 1.0;
    }

    /// <summary>
    /// Generates major ticks at each visible category position.
    /// </summary>
    public IReadOnlyList<double> GetTicks(FRange range, double approxStep)
    {
        if (_categories.Count == 0 || !ValidationHelper.IsFinite(range.Min) || !ValidationHelper.IsFinite(range.Max) || range.Max < range.Min)
        {
            return Array.Empty<double>();
        }

        var minIdxDouble = Math.Floor(range.Min / _spacing);
        var maxIdxDouble = Math.Ceiling(range.Max / _spacing);
        if (maxIdxDouble < 0 || minIdxDouble > _categories.Count - 1)
        {
            return Array.Empty<double>();
        }

        var startIndex = (int)Math.Max(0, minIdxDouble);
        var endIndex = (int)Math.Min(_categories.Count - 1, maxIdxDouble);
        if (startIndex > endIndex)
        {
            return Array.Empty<double>();
        }

        var step = 1;
        var rangeSize = range.Max - range.Min;
        if (ValidationHelper.IsFinite(approxStep) && approxStep > _spacing && approxStep < rangeSize)
        {
            var rawStep = Math.Ceiling(approxStep / _spacing);
            step = rawStep >= int.MaxValue ? int.MaxValue : Math.Max(1, (int)rawStep);
        }

        var firstAligned = startIndex;
        if (step > 1 && firstAligned % step != 0)
        {
            firstAligned += step - (firstAligned % step);
        }

        var estimated = firstAligned <= endIndex ? ((endIndex - firstAligned) / step) + 1 : 0;
        var ticks = new List<double>(estimated);
        for (var i = firstAligned; i <= endIndex; i += step)
        {
            var position = i * _spacing;
            if (position >= range.Min && position <= range.Max)
            {
                ticks.Add(position);
            }

            if (i > endIndex - step)
            {
                break;
            }
        }

        return ticks;
    }

    /// <summary>
    /// Generates minor ticks between categories (empty for discrete categories).
    /// </summary>
    public IReadOnlyList<double> GetMinorTicks(FRange range, IReadOnlyList<double> majorTicks)
    {
        return Array.Empty<double>();
    }
}
