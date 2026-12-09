using FastCharts.Core.Abstractions;
using FastCharts.Core.Axes;
using FastCharts.Core.Colors;
using FastCharts.Core.Interaction;
using FastCharts.Core.Legend;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using FastCharts.Core.Services;
using FastCharts.Core.Themes.BuiltIn;
using ReactiveUI;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace FastCharts.Core;

/// <summary>
/// Central mutable chart state (axes, series, viewport, legend, behaviors, interaction state).
/// Uses extracted services for cleaner separation of concerns.
/// </summary>
public sealed class ChartModel : ReactiveObject, IChartModel, IDisposable
{
    private readonly List<AxisBase> _axesList;
    private readonly ReadOnlyCollection<AxisBase> _axesView;
    private readonly IDataRangeCalculatorService _dataRangeCalculator;
    private readonly IInteractionService _interactionService;
    private readonly ILegendSyncService _legendSyncService;
    private readonly IAxisManagementService _axisManagementService;
    private readonly List<SeriesBase> _observedSeries = new List<SeriesBase>();

    private ITheme _theme = new LightTheme();
    private IAxis<double> _xAxis;
    private IAxis<double> _yAxis;
    private IAxis<double>? _yAxisSecondary;
    private Margins _plotMargins = new Margins(48, 16, 16, 36);
    private InteractionState? _interactionState;
    private string _title = "Chart";
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of ChartModel with default services
    /// </summary>
    public ChartModel() : this(
        new DataRangeCalculatorService(),
        new InteractionService(),
        new LegendSyncService(),
        new AxisManagementService())
    {
    }

    /// <summary>
    /// Initializes a new instance of ChartModel with dependency injection support
    /// </summary>
    /// <param name="dataRangeCalculator">Service for calculating data ranges</param>
    /// <param name="interactionService">Service for handling interactions</param>
    /// <param name="legendSyncService">Service for legend synchronization</param>
    /// <param name="axisManagementService">Service for axis management</param>
    public ChartModel(
        IDataRangeCalculatorService dataRangeCalculator,
        IInteractionService interactionService,
        ILegendSyncService legendSyncService,
        IAxisManagementService axisManagementService)
    {
        _dataRangeCalculator = dataRangeCalculator ?? throw new ArgumentNullException(nameof(dataRangeCalculator));
        _interactionService = interactionService ?? throw new ArgumentNullException(nameof(interactionService));
        _legendSyncService = legendSyncService ?? throw new ArgumentNullException(nameof(legendSyncService));
        _axisManagementService = axisManagementService ?? throw new ArgumentNullException(nameof(axisManagementService));

        _xAxis = new NumericAxis();
        _yAxis = new NumericAxis();
        // The axes' VisibleRange is the single source of truth; the viewport reads and writes it.
        Viewport = new Interactivity.AxisViewport(() => XAxis, () => YAxis, () => YAxisSecondary);
        Series = new ObservableCollection<SeriesBase>();
        _axesList = new List<AxisBase> { (AxisBase)_xAxis, (AxisBase)_yAxis };
        _axesView = new ReadOnlyCollection<AxisBase>(_axesList);
        Legend = new LegendModel();
        Series.CollectionChanged += OnSeriesCollectionChanged;
    }

    /// <summary>
    /// Gets or sets the chart title.
    /// </summary>
    public string Title { get => _title; set => this.RaiseAndSetIfChanged(ref _title, value); }
    /// <summary>
    /// Gets or sets the visual theme.
    /// </summary>
    public ITheme Theme { get => _theme; set => this.RaiseAndSetIfChanged(ref _theme, value); }
    /// <summary>
    /// Gets the X axis.
    /// </summary>
    public IAxis<double> XAxis { get => _xAxis; private set => this.RaiseAndSetIfChanged(ref _xAxis, value); }
    /// <summary>
    /// Gets the primary Y axis.
    /// </summary>
    public IAxis<double> YAxis { get => _yAxis; private set => this.RaiseAndSetIfChanged(ref _yAxis, value); }
    /// <summary>
    /// Gets the secondary Y axis, or <c>null</c> when there is none.
    /// </summary>
    public IAxis<double>? YAxisSecondary { get => _yAxisSecondary; private set => this.RaiseAndSetIfChanged(ref _yAxisSecondary, value); }
    /// <summary>
    /// Gets or sets the margins between the surface and the plot area (default 48, 16, 16, 36).
    /// </summary>
    public Margins PlotMargins { get => _plotMargins; set => this.RaiseAndSetIfChanged(ref _plotMargins, value); }

    /// <summary>
    /// Gets or sets the interaction state shared by the behaviors and the renderer.
    /// </summary>
    public InteractionState? InteractionState
    {
        get => _interactionState;
        set
        {
            this.RaiseAndSetIfChanged(ref _interactionState, value);
            _interactionService.UpdateInteractionState(value);
        }
    }

    /// <summary>
    /// Gets the visible window, a view over the visible ranges of the axes.
    /// </summary>
    public IViewport Viewport { get; }
    /// <summary>
    /// Gets the series of the chart.
    /// </summary>
    public ObservableCollection<SeriesBase> Series { get; }
    /// <summary>
    /// Gets every axis of the chart.
    /// </summary>
    public IReadOnlyList<AxisBase> Axes => _axesView;
    IReadOnlyList<AxisBase> IChartModel.Axes => Axes;
    IReadOnlyList<SeriesBase> IChartModel.Series => Series;
    /// <summary>
    /// Gets the legend model.
    /// </summary>
    public LegendModel Legend { get; }

    /// <summary>
    /// Gets the color axis mapping heatmap values to colors (gradient, range, color bar settings).
    /// </summary>
    public ColorAxis ColorAxis { get; } = new ColorAxis();
    /// <summary>
    /// Gets the interaction behaviors, run in order for each event.
    /// </summary>
    public IList<IBehavior> Behaviors { get; } = new List<IBehavior>();

    /// <summary>
    /// Collection of chart annotations (P1-ANN-LINE)
    /// </summary>
    public ObservableCollection<IAnnotation> Annotations { get; } = new ObservableCollection<IAnnotation>();

    /// <summary>
    /// Raised when the chart must be redrawn although no model property changed: a series'
    /// data was mutated (see <see cref="SeriesBase.Changed"/>) or <see cref="Invalidate"/> was
    /// called. Hosts such as the WPF FastChart control redraw on it. May be raised from a
    /// background thread when series are fed from one.
    /// </summary>
    public event EventHandler? Invalidated;

    /// <summary>
    /// Requests a redraw from hosting controls, e.g. after mutating series data directly.
    /// MVVM-friendly: view models can refresh the view without referencing it.
    /// </summary>
    public void Invalidate()
    {
        Invalidated?.Invoke(this, EventArgs.Empty);
    }

    private void OnSeriesCollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        if (_disposed)
        {
            return;
        }

        _legendSyncService.SyncLegendWithSeries(Legend, Series);
        ObserveSeries();
    }

    /// <summary>
    /// Re-subscribes to the Changed event of the current series (handles add/remove/reset alike).
    /// </summary>
    private void ObserveSeries()
    {
        UnobserveSeries();
        foreach (var series in Series)
        {
            series.Changed += OnSeriesChanged;
            _observedSeries.Add(series);
        }
    }

    private void UnobserveSeries()
    {
        foreach (var series in _observedSeries)
        {
            series.Changed -= OnSeriesChanged;
        }

        _observedSeries.Clear();
    }

    private void OnSeriesChanged(object? sender, EventArgs e)
    {
        Invalidate();
    }

    /// <summary>
    /// Ensures a secondary Y axis exists, creating one if necessary
    /// </summary>
    public void EnsureSecondaryYAxis()
    {
        if (YAxisSecondary != null)
        {
            return;
        }

        var secondary = _axisManagementService.EnsureSecondaryYAxis(YAxisSecondary, _axesList);

        // Until series are fitted on it, a new secondary axis mirrors the primary one
        secondary.DataRange = YAxis.DataRange;
        secondary.VisibleRange = YAxis.VisibleRange;
        YAxisSecondary = secondary;
    }

    /// <summary>
    /// Replaces the X axis with a new axis, preserving data range
    /// </summary>
    /// <param name="newAxis">New X axis to replace with</param>
    public void ReplaceXAxis(IAxis<double> newAxis)
    {
        XAxis = _axisManagementService.ReplaceXAxis(XAxis, newAxis, _axesList);
    }

    /// <summary>
    /// Replaces the Y axis with a new axis, preserving data range
    /// </summary>
    /// <param name="newAxis">New Y axis to replace with</param>
    public void ReplaceYAxis(IAxis<double> newAxis)
    {
        YAxis = _axisManagementService.ReplaceYAxis(YAxis, newAxis, _axesList);
    }

    /// <summary>
    /// Replaces the secondary Y axis with a new axis, preserving data range
    /// </summary>
    /// <param name="newAxis">New secondary Y axis to replace with</param>
    public void ReplaceSecondaryYAxis(IAxis<double> newAxis)
    {
        EnsureSecondaryYAxis();
        YAxisSecondary = _axisManagementService.ReplaceSecondaryYAxis(YAxisSecondary, newAxis, _axesList);
    }

    /// <summary>
    /// Converts the X axis to logarithmic scale with specified base
    /// </summary>
    /// <param name="logBase">Base for logarithmic scaling (default: 10)</param>
    public void SetXAxisLogarithmic(double logBase = 10.0)
    {
        var logAxis = new LogNumericAxis(logBase);

        // Preserve current visible range if valid for log scale
        var currentRange = XAxis.VisibleRange;
        if (currentRange.Min > 0 && currentRange.Max > 0)
        {
            logAxis.SetVisibleRange(currentRange.Min, currentRange.Max);
        }

        ReplaceXAxis(logAxis);
    }

    /// <summary>
    /// Converts the Y axis to logarithmic scale with specified base
    /// </summary>
    /// <param name="logBase">Base for logarithmic scaling (default: 10)</param>
    public void SetYAxisLogarithmic(double logBase = 10.0)
    {
        var logAxis = new LogNumericAxis(logBase);

        // Preserve current visible range if valid for log scale
        var currentRange = YAxis.VisibleRange;
        if (currentRange.Min > 0 && currentRange.Max > 0)
        {
            logAxis.SetVisibleRange(currentRange.Min, currentRange.Max);
        }

        ReplaceYAxis(logAxis);
    }

    /// <summary>
    /// Converts the secondary Y axis to logarithmic scale with specified base
    /// </summary>
    /// <param name="logBase">Base for logarithmic scaling (default: 10)</param>
    public void SetSecondaryYAxisLogarithmic(double logBase = 10.0)
    {
        EnsureSecondaryYAxis();

        var logAxis = new LogNumericAxis(logBase);

        // Preserve current visible range if valid for log scale
        if (YAxisSecondary != null)
        {
            var currentRange = YAxisSecondary.VisibleRange;
            if (currentRange.Min > 0 && currentRange.Max > 0)
            {
                logAxis.SetVisibleRange(currentRange.Min, currentRange.Max);
            }
        }

        ReplaceSecondaryYAxis(logAxis);
    }

    /// <summary>
    /// Converts X axis back to linear scale
    /// </summary>
    public void SetXAxisLinear()
    {
        var linearAxis = new NumericAxis();

        // Preserve current visible range
        var currentRange = XAxis.VisibleRange;
        linearAxis.SetVisibleRange(currentRange.Min, currentRange.Max);

        ReplaceXAxis(linearAxis);
    }

    /// <summary>
    /// Converts Y axis back to linear scale
    /// </summary>
    public void SetYAxisLinear()
    {
        var linearAxis = new NumericAxis();

        // Preserve current visible range
        var currentRange = YAxis.VisibleRange;
        linearAxis.SetVisibleRange(currentRange.Min, currentRange.Max);

        ReplaceYAxis(linearAxis);
    }

    /// <summary>
    /// Converts secondary Y axis back to linear scale
    /// </summary>
    public void SetSecondaryYAxisLinear()
    {
        if (YAxisSecondary == null)
        {
            return;
        }

        var linearAxis = new NumericAxis();

        // Preserve current visible range
        var currentRange = YAxisSecondary.VisibleRange;
        linearAxis.SetVisibleRange(currentRange.Min, currentRange.Max);

        ReplaceSecondaryYAxis(linearAxis);
    }

    /// <summary>
    /// Adds a series to the chart and automatically fits the data range
    /// </summary>
    /// <param name="series">Series to add</param>
    public void AddSeries(SeriesBase series)
    {
        Series.Add(series);
        AutoFitDataRange();
    }

    /// <summary>
    /// One-liner: plots X/Y pairs (e.g. a <c>Dictionary&lt;double, double&gt;</c>) as a line.
    /// Points are sorted by X automatically; the view auto-fits the data.
    /// </summary>
    /// <param name="data">X/Y pairs (key = X, value = Y)</param>
    /// <param name="title">Optional legend title</param>
    /// <returns>The created line series, for further customization</returns>
    public LineSeries AddSeries(IEnumerable<KeyValuePair<double, double>> data, string? title = null)
    {
        var series = new LineSeries(data) { Title = title };
        AddSeries(series);
        return series;
    }

    /// <summary>
    /// One-liner: plots Y values as a line, X being the 0-based index.
    /// </summary>
    /// <param name="values">Y values</param>
    /// <param name="title">Optional legend title</param>
    /// <returns>The created line series, for further customization</returns>
    public LineSeries AddSeries(IEnumerable<double> values, string? title = null)
    {
        var series = new LineSeries(values) { Title = title };
        AddSeries(series);
        return series;
    }

    /// <summary>
    /// One-liner: plots X/Y pairs as the requested series kind
    /// (line, area, scatter, bar, or step line). Points are sorted by X.
    /// </summary>
    /// <param name="data">X/Y pairs (key = X, value = Y)</param>
    /// <param name="kind">Series kind to create</param>
    /// <param name="title">Optional legend title</param>
    /// <returns>The created series, for further customization</returns>
    public SeriesBase AddSeries(IEnumerable<KeyValuePair<double, double>> data, ChartKind kind, string? title = null)
    {
        var sorted = new LineSeries(data).Data; // sorted PointD list

        SeriesBase series = kind switch
        {
            ChartKind.Area => new AreaSeries(sorted) { Title = title },
            ChartKind.Scatter => new ScatterSeries(sorted) { Title = title },
            ChartKind.Bar => new BarSeries(ToBarPoints(sorted)) { Title = title },
            ChartKind.StepLine => new StepLineSeries(sorted) { Title = title },
            _ => new LineSeries(sorted) { Title = title }
        };

        AddSeries(series);
        return series;
    }

    /// <summary>
    /// One-liner: bins raw values into a histogram and plots it as contiguous bars.
    /// Bin count is chosen automatically (Sturges' rule) unless <paramref name="binCount"/>
    /// is supplied. The view auto-fits the data.
    /// </summary>
    /// <param name="values">Raw sample values (NaN/infinities ignored)</param>
    /// <param name="binCount">Optional fixed bin count; null = automatic</param>
    /// <param name="title">Optional legend title</param>
    /// <returns>The created bar series, for further customization</returns>
    public BarSeries AddHistogram(IEnumerable<double> values, int? binCount = null, string? title = null)
    {
        var series = HistogramBuilder.Build(values, binCount);
        series.Title = title;
        AddSeries(series);
        return series;
    }

    /// <summary>
    /// One-liner: plots a grid of values as a heatmap colored through <see cref="ColorAxis"/>.
    /// The view auto-fits the grid extent and the color range follows the data.
    /// </summary>
    /// <param name="values">Row-major cell values (columns x rows items), row 0 being the lowest Y</param>
    /// <param name="columns">Number of columns (X direction)</param>
    /// <param name="rows">Number of rows (Y direction)</param>
    /// <param name="xMin">X coordinate of the left edge of the grid</param>
    /// <param name="xMax">X coordinate of the right edge of the grid</param>
    /// <param name="yMin">Y coordinate of the bottom edge of the grid</param>
    /// <param name="yMax">Y coordinate of the top edge of the grid</param>
    /// <param name="title">Optional legend title</param>
    /// <returns>The created heatmap series, for further customization</returns>
    public HeatmapSeries AddHeatmap(double[] values, int columns, int rows, double xMin, double xMax, double yMin, double yMax, string? title = null)
    {
        var series = new HeatmapSeries(values, columns, rows, xMin, xMax, yMin, yMax) { Title = title };
        if (series.TryGetValueRange(out var range))
        {
            ColorAxis.FitTo(range.Min, range.Max);
        }

        AddSeries(series);
        return series;
    }

    private static List<BarPoint> ToBarPoints(IList<PointD> points)
    {
        var bars = new List<BarPoint>(points.Count);
        for (var i = 0; i < points.Count; i++)
        {
            bars.Add(new BarPoint(points[i].X, points[i].Y));
        }

        return bars;
    }

    /// <summary>
    /// Clears all series and resets axis ranges to defaults
    /// </summary>
    public void ClearSeries()
    {
        Series.Clear();
        _axisManagementService.ClearAxisRanges(XAxis, YAxis, YAxisSecondary, Viewport);
    }

    /// <summary>
    /// Updates scales for all axes based on pixel dimensions
    /// </summary>
    /// <param name="widthPx">Chart width in pixels</param>
    /// <param name="heightPx">Chart height in pixels</param>
    public void UpdateScales(double widthPx, double heightPx)
    {
        _axisManagementService.UpdateScales(XAxis, YAxis, YAxisSecondary, Viewport, widthPx, heightPx);
    }

    /// <summary>
    /// Automatically calculates and applies data ranges from all series
    /// </summary>
    public void AutoFitDataRange()
    {
        var result = _dataRangeCalculator.CalculateDataRanges(Series);
        ApplyDataRangeResult(result);
    }

    /// <summary>
    /// Performs zoom operation at specified center point
    /// </summary>
    /// <param name="factorX">Zoom factor for X axis (> 0)</param>
    /// <param name="factorY">Zoom factor for Y axis (> 0)</param>
    /// <param name="centerDataX">Center point X in data coordinates</param>
    /// <param name="centerDataY">Center point Y in data coordinates</param>
    public void ZoomAt(double factorX, double factorY, double centerDataX, double centerDataY)
    {
        _interactionService.ZoomAt(XAxis, YAxis, YAxisSecondary, factorX, factorY, centerDataX, centerDataY);
    }

    /// <summary>
    /// Performs pan operation by specified deltas
    /// </summary>
    /// <param name="deltaDataX">Pan delta for X axis in data coordinates</param>
    /// <param name="deltaDataY">Pan delta for Y axis in data coordinates</param>
    public void Pan(double deltaDataX, double deltaDataY)
    {
        _interactionService.Pan(XAxis, YAxis, YAxisSecondary, deltaDataX, deltaDataY);
    }

    /// <summary>
    /// Adds an annotation to the chart
    /// </summary>
    /// <param name="annotation">Annotation to add</param>
    public void AddAnnotation(IAnnotation annotation)
    {
        if (annotation != null)
        {
            Annotations.Add(annotation);
        }
    }

    /// <summary>
    /// Removes an annotation from the chart
    /// </summary>
    /// <param name="annotation">Annotation to remove</param>
    /// <returns>True if the annotation was found and removed, false otherwise</returns>
    public bool RemoveAnnotation(IAnnotation annotation)
    {
        return annotation != null && Annotations.Remove(annotation);
    }

    /// <summary>
    /// Clears all annotations from the chart
    /// </summary>
    public void ClearAnnotations()
    {
        Annotations.Clear();
    }

    private void ApplyDataRangeResult(DataRangeCalculationResult result)
    {
        if (!result.HasData)
        {
            return;
        }

        if (result.HasX)
        {
            XAxis.DataRange = result.XRange;
        }

        if (result.HasPrimary)
        {
            YAxis.DataRange = result.PrimaryYRange;
        }

        if (result.HasSecondary)
        {
            EnsureSecondaryYAxis();
            YAxisSecondary!.DataRange = result.SecondaryYRange;
        }

        Viewport.SetVisible(XAxis.DataRange, YAxis.DataRange);

        // The secondary axis fits its own series; without any, it mirrors the primary axis
        if (YAxisSecondary != null)
        {
            YAxisSecondary.VisibleRange = result.HasSecondary ? YAxisSecondary.DataRange : YAxis.VisibleRange;
        }
    }

    /// <summary>
    /// Detaches from the series and disposes the axes, theme and viewport when they are disposable.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Series.CollectionChanged -= OnSeriesCollectionChanged;
        UnobserveSeries();

        foreach (var axis in _axesList.OfType<IDisposable>())
        {
            axis.Dispose();
        }

        if (_theme is IDisposable themeDisposable)
        {
            themeDisposable.Dispose();
        }

        if (Viewport is IDisposable viewportDisposable)
        {
            viewportDisposable.Dispose();
        }

        foreach (var series in Series.OfType<IDisposable>())
        {
            series.Dispose();
        }

        foreach (var behavior in Behaviors.OfType<IDisposable>())
        {
            behavior.Dispose();
        }

        Series.Clear();
        Behaviors.Clear();
        _axesList.Clear();
        _disposed = true;
    }
}
