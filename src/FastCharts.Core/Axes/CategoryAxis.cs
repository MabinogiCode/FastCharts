using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Axes.Ticks;
using FastCharts.Core.Helpers;
using FastCharts.Core.Primitives;
using FastCharts.Core.Scales;

namespace FastCharts.Core.Axes;

/// <summary>
/// Categorical axis implementation for discrete string labels with custom spacing.
/// Ideal for bar charts and other discrete data visualizations.
/// </summary>
public sealed class CategoryAxis : AxisBase, IAxis<double>
{
    private readonly List<string> _categories;
    private readonly ReadOnlyCollection<string> _categoriesView;
    private CategoryTicker _categoryTicker;
    private double _categorySpacing = 1.0;

    /// <summary>
    /// Initializes a new CategoryAxis with empty categories.
    /// </summary>
    public CategoryAxis()
    {
        _categories = new List<string>();
        _categoriesView = new ReadOnlyCollection<string>(_categories);
        _categoryTicker = new CategoryTicker(_categories, _categorySpacing);
        Scale = new LinearScale(0, 0, 0, 1);
        DataRange = new FRange(0, 0);
        VisibleRange = DataRange;
    }

    /// <summary>
    /// Initializes a new CategoryAxis with predefined categories.
    /// </summary>
    /// <param name="categories">List of category labels.</param>
    public CategoryAxis(IEnumerable<string>? categories)
    {
        _categories = categories?.Where(c => !string.IsNullOrWhiteSpace(c)).ToList() ?? new List<string>();
        _categoriesView = new ReadOnlyCollection<string>(_categories);
        _categoryTicker = new CategoryTicker(_categories, _categorySpacing);

        var maxIndex = Math.Max(_categories.Count - 1, 0);
        Scale = new LinearScale(0, maxIndex, 0, 1);
        DataRange = new FRange(0, maxIndex);
        VisibleRange = DataRange;
    }

    /// <summary>
    /// Gets the read-only list of categories for this axis.
    /// </summary>
    public IReadOnlyList<string> Categories => _categoriesView;

    /// <summary>
    /// Gets or sets the spacing between categories (default 1.0; must be positive and finite).
    /// </summary>
    public double CategorySpacing
    {
        get => _categorySpacing;
        set
        {
            if (!ValidationHelper.IsFinite(value) || value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Category spacing must be positive and finite.");
            }

            _categorySpacing = value;
            UpdateInternalState();
        }
    }

    /// <inheritdoc />
    public IScale<double> Scale { get; private set; }

    /// <inheritdoc />
    public ITicker<double> Ticker => _categoryTicker;

    /// <summary>
    /// Adds a category to the axis.
    /// </summary>
    public void AddCategory(string? category)
    {
        if (string.IsNullOrWhiteSpace(category))
        {
            return;
        }

        _categories.Add(category!);
        UpdateInternalState();
    }

    /// <summary>
    /// Adds multiple categories to the axis.
    /// </summary>
    public void AddCategories(IEnumerable<string> categories)
    {
        if (categories == null)
        {
            return;
        }

        var validCategories = categories.Where(c => !string.IsNullOrWhiteSpace(c));
        _categories.AddRange(validCategories);
        UpdateInternalState();
    }

    /// <summary>
    /// Sets the categories, replacing existing ones.
    /// </summary>
    public void SetCategories(IEnumerable<string> categories)
    {
        _categories.Clear();
        if (categories != null)
        {
            var validCategories = categories.Where(c => !string.IsNullOrWhiteSpace(c));
            _categories.AddRange(validCategories);
        }

        UpdateInternalState();
    }

    /// <summary>
    /// Clears all categories.
    /// </summary>
    public void ClearCategories()
    {
        _categories.Clear();
        UpdateInternalState();
    }

    /// <summary>
    /// Gets the numeric position for a category label, or -1 if not found.
    /// </summary>
    public double GetCategoryPosition(string? category)
    {
        if (string.IsNullOrWhiteSpace(category))
        {
            return -1;
        }

        var index = _categories.IndexOf(category!);
        return index >= 0 ? index * _categorySpacing : -1;
    }

    /// <summary>
    /// Gets the category label at a given numeric position, or null if invalid.
    /// </summary>
    public string? GetCategoryAt(double position)
    {
        if (!ValidationHelper.IsFinite(position))
        {
            return null;
        }

        var index = (int)Math.Round(position / _categorySpacing);
        return index >= 0 && index < _categories.Count ? _categories[index] : null;
    }

    /// <summary>
    /// Gets the category index for a given position, or -1 if invalid.
    /// </summary>
    public int GetCategoryIndex(double position)
    {
        if (!ValidationHelper.IsFinite(position))
        {
            return -1;
        }

        var index = (int)Math.Round(position / _categorySpacing);
        return index >= 0 && index < _categories.Count ? index : -1;
    }

    /// <inheritdoc />
    public override void UpdateScale(double pixelMin, double pixelMax)
    {
        if (IsInverted)
        {
            (pixelMin, pixelMax) = (pixelMax, pixelMin);
        }

        Scale = new LinearScale(VisibleRange.Min, VisibleRange.Max, pixelMin, pixelMax);
    }

    /// <inheritdoc />
    public override string? FormatValue(double value, FRange visibleRange)
    {
        return GetCategoryAt(value) ?? value.ToString("F0", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Sets the visible range of categories by index.
    /// </summary>
    public void SetVisibleCategories(int startIndex, int endIndex)
    {
        if (_categories.Count == 0)
        {
            VisibleRange = new FRange(0, 0);
            return;
        }

        if (startIndex > endIndex)
        {
            (startIndex, endIndex) = (endIndex, startIndex);
        }

        startIndex = Math.Max(0, Math.Min(startIndex, _categories.Count - 1));
        endIndex = Math.Max(startIndex, Math.Min(endIndex, _categories.Count - 1));
        VisibleRange = new FRange(startIndex * _categorySpacing, endIndex * _categorySpacing);
    }

    /// <inheritdoc />
    public override void SetVisibleRange(double min, double max)
    {
        if (!ValidationHelper.IsFinite(min) || !ValidationHelper.IsFinite(max))
        {
            return;
        }

        if (min > max)
        {
            (min, max) = (max, min);
        }

        var maxValue = Math.Max(_categories.Count - 1, 0) * _categorySpacing;
        min = Math.Max(0, Math.Min(min, maxValue));
        max = Math.Max(min, Math.Min(max, maxValue));

        VisibleRange = new FRange(min, max);
    }

    /// <summary>
    /// Returns the category names that fall inside the given range.
    /// </summary>
    public IEnumerable<string> GetVisibleLabels(FRange visibleRange)
    {
        if (_categories.Count == 0 || !ValidationHelper.IsFinite(visibleRange.Min) || !ValidationHelper.IsFinite(visibleRange.Max) || visibleRange.Max < visibleRange.Min)
        {
            yield break;
        }

        var minIdxDouble = Math.Floor(visibleRange.Min / _categorySpacing);
        var maxIdxDouble = Math.Ceiling(visibleRange.Max / _categorySpacing);
        if (maxIdxDouble < 0 || minIdxDouble > _categories.Count - 1)
        {
            yield break;
        }

        var startIndex = (int)Math.Max(0, minIdxDouble);
        var endIndex = (int)Math.Min(_categories.Count - 1, maxIdxDouble);
        for (var i = startIndex; i <= endIndex; i++)
        {
            var pos = i * _categorySpacing;
            if (pos >= visibleRange.Min && pos <= visibleRange.Max)
            {
                yield return _categories[i];
            }
        }
    }

    private void UpdateInternalState()
    {
        var maxIndex = Math.Max(_categories.Count - 1, 0);
        DataRange = new FRange(0, maxIndex * _categorySpacing);

        if (VisibleRange.Max > DataRange.Max || VisibleRange.Min < DataRange.Min)
        {
            VisibleRange = DataRange;
        }

        _categoryTicker = new CategoryTicker(_categories, _categorySpacing);
    }
}
