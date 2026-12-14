using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Axes;
using FastCharts.Core.Colors;
using FastCharts.Core.Interaction;
using FastCharts.Core.Legend;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using FastCharts.Core.Services;
using FastCharts.Core.Themes.BuiltIn;

namespace FastCharts.Core;

/// <summary>
/// Central mutable chart state (axes, series, viewport, legend, behaviors, annotations, interaction state).
/// Uses <see cref="ObservableObject"/> for standard <see cref="System.ComponentModel.INotifyPropertyChanged"/> notifications
/// with zero external UI/reactive dependencies.
/// </summary>
public sealed class ChartModel : ObservableObject, IChartModel, IDisposable
{
    private readonly List<AxisBase> _axesList;
    private readonly ReadOnlyCollection<AxisBase> _axesView;
    private readonly IDataRangeCalculatorService _dataRangeCalculator;
    private readonly IInteractionService _interactionService;
    private readonly ILegendSyncService _legendSyncService;
    private readonly IAxisManagementService _axisManagementService;
    private readonly List<SeriesBase> _observedSeries = new List<SeriesBase>();
    private AxisBase? _observedXAxis;
    private AxisBase? _observedYAxis;
    private AxisBase? _observedYAxisSecondary;

    private ITheme _theme = new LightTheme();
    private IAxis<double> _xAxis;
    private IAxis<double> _yAxis;
    private IAxis<double>? _yAxisSecondary;
    private Margins _plotMargins = new Margins(48, 16, 16, 36);
    private InteractionState? _interactionState;
    private string _title = "Chart";
    private bool _showTitle;
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of ChartModel with default services.
    /// </summary>
    public ChartModel() : this(
        new DataRangeCalculatorService(),
        new InteractionService(),
        new LegendSyncService(),
        new AxisManagementService())
    {
    }

    /// <summary>
    /// Initializes a new instance of ChartModel with dependency injection support.
    /// </summary>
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
        Viewport = new Interactivity.AxisViewport(() => XAxis, () => YAxis, () => YAxisSecondary);
        Series = new ObservableCollection<SeriesBase>();
        _axesList = new List<AxisBase> { (AxisBase)_xAxis, (AxisBase)_yAxis };
        _axesView = new ReadOnlyCollection<AxisBase>(_axesList);
        Legend = new LegendModel();
        Series.CollectionChanged += OnSeriesCollectionChanged;
        Legend.Changed += OnComponentChanged;
        ColorAxis.Changed += OnComponentChanged;
        ObserveAxes();
    }

    /// <summary>
    /// Raised internally when the model begins disposing so link groups can unlink cleanly.
    /// </summary>
    internal event EventHandler? Disposing;

    /// <summary>
    /// Gets or sets the chart title. Set <see cref="ShowTitle"/> to <c>true</c> to render it above the plot.
    /// </summary>
    public string Title { get => _title; set => SetProperty(ref _title, value); }

    /// <summary>
    /// Gets or sets whether <see cref="Title"/> is rendered above the plot area (default <c>false</c>).
    /// </summary>
    public bool ShowTitle { get => _showTitle; set => SetProperty(ref _showTitle, value); }

    /// <summary>
    /// Gets or sets the visual theme.
    /// </summary>
    public ITheme Theme
    {
        get => _theme;
        set
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            SetProperty(ref _theme, value);
        }
    }

    /// <summary>
    /// Gets the X axis.
    /// </summary>
    public IAxis<double> XAxis { get => _xAxis; private set => SetProperty(ref _xAxis, value); }

    /// <summary>
    /// Gets the primary Y axis.
    /// </summary>
    public IAxis<double> YAxis { get => _yAxis; private set => SetProperty(ref _yAxis, value); }

    /// <summary>
    /// Gets the secondary Y axis, or <c>null</c> when there is none.
    /// </summary>
    public IAxis<double>? YAxisSecondary { get => _yAxisSecondary; private set => SetProperty(ref _yAxisSecondary, value); }

    /// <summary>
    /// Gets or sets the margins between the surface and the plot area (default 48, 16, 16, 36).
    /// </summary>
    public Margins PlotMargins { get => _plotMargins; set => SetProperty(ref _plotMargins, value); }

    /// <summary>
    /// Gets or sets the interaction state shared by the behaviors and the renderer.
    /// </summary>
    public InteractionState? InteractionState
    {
        get => _interactionState;
        set => SetProperty(ref _interactionState, value);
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
    /// Collection of chart annotations.
    /// </summary>
    public ObservableCollection<IAnnotation> Annotations { get; } = new ObservableCollection<IAnnotation>();

    /// <summary>
    /// Raised when the chart must be redrawn although no model property changed: a series'
    /// data was mutated (see <see cref="SeriesBase.Changed"/>) or <see cref="Invalidate"/> was
    /// called. May be raised from a background thread when series are fed from one.
    /// </summary>
    public event EventHandler? Invalidated;

    /// <summary>
    /// Requests a redraw from hosting controls, e.g. after mutating series data directly.
    /// </summary>
    public void Invalidate()
    {
        if (!_disposed)
        {
            Invalidated?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnSeriesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_disposed)
        {
            return;
        }

        _legendSyncService.SyncLegendWithSeries(Legend, Series);
        ObserveSeries();
    }

    private void ObserveSeries()
    {
        UnobserveSeries();
        for (var i = 0; i < Series.Count; i++)
        {
            var series = Series[i];
            if (series == null)
            {
                continue;
            }

            series.Changed += OnSeriesChanged;
            _observedSeries.Add(series);
        }
    }

    private void UnobserveSeries()
    {
        for (var i = 0; i < _observedSeries.Count; i++)
        {
            _observedSeries[i].Changed -= OnSeriesChanged;
        }

        _observedSeries.Clear();
    }

    private void OnSeriesChanged(object? sender, EventArgs e)
    {
        if (sender is SeriesBase series)
        {
            var item = Legend.FindBySeries(series);
            if (item != null)
            {
                if (series.Title != null && item.Title != series.Title)
                {
                    item.Title = series.Title;
                }

                if (item.IsVisible != series.IsVisible)
                {
                    item.IsVisible = series.IsVisible;
                }
            }
        }

        Invalidate();
    }

    private void OnComponentChanged(object? sender, EventArgs e)
    {
        Invalidate();
    }

    private void ObserveAxes()
    {
        UnobserveAxes();
        _observedXAxis = XAxis as AxisBase;
        _observedYAxis = YAxis as AxisBase;
        _observedYAxisSecondary = YAxisSecondary as AxisBase;

        if (_observedXAxis != null)
        {
            _observedXAxis.Changed += OnComponentChanged;
        }

        if (_observedYAxis != null)
        {
            _observedYAxis.Changed += OnComponentChanged;
        }

        if (_observedYAxisSecondary != null)
        {
            _observedYAxisSecondary.Changed += OnComponentChanged;
        }
    }

    private void UnobserveAxes()
    {
        if (_observedXAxis != null)
        {
            _observedXAxis.Changed -= OnComponentChanged;
            _observedXAxis = null;
        }

        if (_observedYAxis != null)
        {
            _observedYAxis.Changed -= OnComponentChanged;
            _observedYAxis = null;
        }

        if (_observedYAxisSecondary != null)
        {
            _observedYAxisSecondary.Changed -= OnComponentChanged;
            _observedYAxisSecondary = null;
        }
    }

    /// <summary>
    /// Ensures a secondary Y axis exists, creating one if necessary.
    /// </summary>
    public void EnsureSecondaryYAxis()
    {
        if (YAxisSecondary != null)
        {
            return;
        }

        var secondary = _axisManagementService.EnsureSecondaryYAxis(YAxisSecondary, _axesList);
        secondary.DataRange = YAxis.DataRange;
        secondary.VisibleRange = YAxis.VisibleRange;
        YAxisSecondary = secondary;
        ObserveAxes();
    }

    /// <summary>
    /// Replaces the X axis with a new axis, preserving data range.
    /// </summary>
    public void ReplaceXAxis(IAxis<double> newAxis)
    {
        XAxis = _axisManagementService.ReplaceXAxis(XAxis, newAxis, _axesList);
        ObserveAxes();
    }

    /// <summary>
    /// Replaces the Y axis with a new axis, preserving data range.
    /// </summary>
    public void ReplaceYAxis(IAxis<double> newAxis)
    {
        YAxis = _axisManagementService.ReplaceYAxis(YAxis, newAxis, _axesList);
        ObserveAxes();
    }

    /// <summary>
    /// Replaces the secondary Y axis with a new axis, preserving data range.
    /// </summary>
    public void ReplaceSecondaryYAxis(IAxis<double> newAxis)
    {
        EnsureSecondaryYAxis();
        YAxisSecondary = _axisManagementService.ReplaceSecondaryYAxis(YAxisSecondary, newAxis, _axesList);
        ObserveAxes();
    }

    /// <summary>
    /// Converts the X axis to logarithmic scale with specified base.
    /// </summary>
    public void SetXAxisLogarithmic(double logBase = 10.0)
    {
        var logAxis = new LogarithmicAxis(logBase);
        var currentRange = XAxis.VisibleRange;
        if (currentRange.Min > 0 && currentRange.Max > 0)
        {
            logAxis.SetVisibleRange(currentRange.Min, currentRange.Max);
        }

        ReplaceXAxis(logAxis);
    }

    /// <summary>
    /// Converts the Y axis to logarithmic scale with specified base.
    /// </summary>
    public void SetYAxisLogarithmic(double logBase = 10.0)
    {
        var logAxis = new LogarithmicAxis(logBase);
        var currentRange = YAxis.VisibleRange;
        if (currentRange.Min > 0 && currentRange.Max > 0)
        {
            logAxis.SetVisibleRange(currentRange.Min, currentRange.Max);
        }

        ReplaceYAxis(logAxis);
    }

    /// <summary>
    /// Converts the secondary Y axis to logarithmic scale with specified base.
    /// </summary>
    public void SetSecondaryYAxisLogarithmic(double logBase = 10.0)
    {
        EnsureSecondaryYAxis();
        var logAxis = new LogarithmicAxis(logBase);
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
    /// Converts X axis back to linear scale.
    /// </summary>
    public void SetXAxisLinear()
    {
        var linearAxis = new NumericAxis();
        var currentRange = XAxis.VisibleRange;
        linearAxis.SetVisibleRange(currentRange.Min, currentRange.Max);
        ReplaceXAxis(linearAxis);
    }

    /// <summary>
    /// Converts Y axis back to linear scale.
    /// </summary>
    public void SetYAxisLinear()
    {
        var linearAxis = new NumericAxis();
        var currentRange = YAxis.VisibleRange;
        linearAxis.SetVisibleRange(currentRange.Min, currentRange.Max);
        ReplaceYAxis(linearAxis);
    }

    /// <summary>
    /// Converts secondary Y axis back to linear scale.
    /// </summary>
    public void SetSecondaryYAxisLinear()
    {
        if (YAxisSecondary == null)
        {
            return;
        }

        var linearAxis = new NumericAxis();
        var currentRange = YAxisSecondary.VisibleRange;
        linearAxis.SetVisibleRange(currentRange.Min, currentRange.Max);
        ReplaceSecondaryYAxis(linearAxis);
    }

    /// <summary>
    /// Adds a series to the chart and automatically fits the data range.
    /// </summary>
    public void AddSeries(SeriesBase series)
    {
        if (series == null)
        {
            throw new ArgumentNullException(nameof(series));
        }

        Series.Add(series);
        AutoFitDataRange();
    }

    /// <summary>
    /// One-liner: plots X/Y pairs as a line, sorted by X.
    /// </summary>
    public LineSeries AddSeries(IEnumerable<KeyValuePair<double, double>> data, string? title = null)
    {
        var series = new LineSeries(data) { Title = title };
        AddSeries(series);
        return series;
    }

    /// <summary>
    /// One-liner: plots Y values as a line, X being the 0-based index.
    /// </summary>
    public LineSeries AddSeries(IEnumerable<double> values, string? title = null)
    {
        var series = new LineSeries(values) { Title = title };
        AddSeries(series);
        return series;
    }

    /// <summary>
    /// One-liner: plots X/Y pairs as the requested series kind, sorted by X.
    /// </summary>
    public SeriesBase AddSeries(IEnumerable<KeyValuePair<double, double>> data, ChartKind kind, string? title = null)
    {
        var sorted = new List<PointD>();
        if (data != null)
        {
            foreach (var pair in data)
            {
                sorted.Add(new PointD(pair.Key, pair.Value));
            }

            sorted.Sort((a, b) => a.X.CompareTo(b.X));
        }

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
    /// </summary>
    public BarSeries AddHistogram(IEnumerable<double> values, int? binCount = null, string? title = null)
    {
        var series = HistogramBuilder.Build(values, binCount);
        series.Title = title;
        AddSeries(series);
        return series;
    }

    /// <summary>
    /// One-liner: plots a grid of values as a heatmap colored through <see cref="ColorAxis"/>.
    /// </summary>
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

    /// <summary>
    /// Removes a series from the chart and optionally disposes it if it implements <see cref="IDisposable"/>.
    /// </summary>
    public bool RemoveSeries(SeriesBase series, bool dispose = false)
    {
        if (series == null || !Series.Remove(series))
        {
            return false;
        }

        if (dispose && series is IDisposable disposable)
        {
            disposable.Dispose();
        }

        return true;
    }

    /// <summary>
    /// Clears all series and resets axis ranges to defaults.
    /// </summary>
    /// <param name="disposeSeries">When true, disposes any removed series implementing <see cref="IDisposable"/>.</param>
    public void ClearSeries(bool disposeSeries = false)
    {
        if (disposeSeries)
        {
            for (var i = 0; i < Series.Count; i++)
            {
                if (Series[i] is IDisposable disposable)
                {
                    disposable.Dispose();
                }
            }
        }

        Series.Clear();
        _axisManagementService.ClearAxisRanges(XAxis, YAxis, YAxisSecondary, Viewport);
    }

    /// <summary>
    /// Updates scales for all axes based on pixel dimensions.
    /// </summary>
    public void UpdateScales(double widthPx, double heightPx)
    {
        _axisManagementService.UpdateScales(XAxis, YAxis, YAxisSecondary, Viewport, widthPx, heightPx);
    }

    /// <summary>
    /// Automatically calculates and applies data ranges from all visible series and auto-fit annotations.
    /// </summary>
    public void AutoFitDataRange()
    {
        var result = _dataRangeCalculator.CalculateDataRanges(Series, Annotations);
        ApplyDataRangeResult(result);
    }

    /// <summary>
    /// Performs zoom operation at specified center point (&gt; 1 zooms in, &lt; 1 zooms out),
    /// matching <see cref="Viewport"/>.<see cref="IViewport.Zoom"/>.
    /// </summary>
    public void ZoomAt(double scaleX, double scaleY, double centerDataX, double centerDataY)
    {
        _interactionService.ZoomAt(XAxis, YAxis, YAxisSecondary, scaleX, scaleY, centerDataX, centerDataY);
    }

    /// <summary>
    /// Performs pan operation by specified deltas.
    /// </summary>
    public void Pan(double deltaDataX, double deltaDataY)
    {
        _interactionService.Pan(XAxis, YAxis, YAxisSecondary, deltaDataX, deltaDataY);
    }

    /// <summary>
    /// Adds an annotation to the chart.
    /// </summary>
    public void AddAnnotation(IAnnotation annotation)
    {
        if (annotation != null)
        {
            Annotations.Add(annotation);
        }
    }

    /// <summary>
    /// Removes an annotation from the chart.
    /// </summary>
    public bool RemoveAnnotation(IAnnotation annotation)
    {
        return annotation != null && Annotations.Remove(annotation);
    }

    /// <summary>
    /// Clears all annotations from the chart.
    /// </summary>
    public void ClearAnnotations()
    {
        Annotations.Clear();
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

    private void ApplyDataRangeResult(DataRangeCalculationResult result)
    {
        if (!result.HasData)
        {
            return;
        }

        if (result.HasX)
        {
            XAxis.DataRange = CoerceForAxis(XAxis, result.XRange);
        }

        if (result.HasPrimary)
        {
            YAxis.DataRange = CoerceForAxis(YAxis, result.PrimaryYRange);
        }

        if (result.HasSecondary)
        {
            EnsureSecondaryYAxis();
            YAxisSecondary!.DataRange = CoerceForAxis(YAxisSecondary, result.SecondaryYRange);
        }

        Viewport.SetVisible(XAxis.DataRange, YAxis.DataRange);

        if (YAxisSecondary != null)
        {
            YAxisSecondary.VisibleRange = result.HasSecondary
                ? YAxisSecondary.DataRange
                : CoerceForAxis(YAxisSecondary, YAxis.VisibleRange);
        }
    }

    private static FRange CoerceForAxis(IAxis<double> axis, FRange range)
    {
        return axis is AxisBase axisBase ? axisBase.CoerceRange(range) : range;
    }

    /// <summary>
    /// Detaches from series, link groups and disposes owned disposable components.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Disposing?.Invoke(this, EventArgs.Empty);

        Series.CollectionChanged -= OnSeriesCollectionChanged;
        Legend.Changed -= OnComponentChanged;
        ColorAxis.Changed -= OnComponentChanged;
        UnobserveAxes();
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

        foreach (var annotation in Annotations.OfType<IDisposable>())
        {
            annotation.Dispose();
        }

        Series.Clear();
        Behaviors.Clear();
        Annotations.Clear();
        Legend.Items.Clear();
        _interactionState?.LegendHits.Clear();
        _interactionState?.TooltipSeries.Clear();
        _axesList.Clear();
        _disposed = true;
    }
}
