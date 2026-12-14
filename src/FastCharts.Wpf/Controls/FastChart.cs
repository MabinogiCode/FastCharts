using System;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using FastCharts.Core;
using FastCharts.Core.Axes;
using FastCharts.Core.Helpers;
using FastCharts.Core.Interaction;
using FastCharts.Core.Interaction.Behaviors;
using FastCharts.Core.Services;
using FastCharts.Rendering.Skia;
using SkiaSharp;
using SkiaSharp.Views.Desktop;
using SkiaSharp.Views.WPF;

namespace FastCharts.Wpf.Controls
{
    /// <summary>
    /// WPF host control for FastCharts with Skia rendering and user interactions (zoom/pan).
    /// Supports CPU (<see cref="SKElement"/>) and opt-in OpenGL GPU (<see cref="SKGLElement"/> via <see cref="UseGpu"/>).
    /// Automatically redraws on model changes, including changes raised from background threads,
    /// with monotonic frame-rate throttling (<see cref="MaxRefreshRate"/>).
    /// </summary>
    [TemplatePart(Name = PartHost, Type = typeof(Border))]
    [TemplatePart(Name = PartSkia, Type = typeof(SKElement))]
    public class FastChart : Control
    {
        private const string PartHost = "PART_Host";
        private const string PartSkia = "PART_Skia";
        private const int MinRefreshRate = 1;
        private const int MaxRefreshRateLimit = 240;
        private const int DefaultRefreshRate = 60;
        private const double DefaultFrameTimeMs = 16.6;

        private readonly SkiaChartRenderer renderer = new SkiaChartRenderer();
        private readonly BehaviorManager behaviorManager = new BehaviorManager();

        private Border? host;
        private SKElement? rasterElement;
        private FrameworkElement? surfaceElement;
        private bool initializedForCurrentModel;
        private long lastRedrawTimestamp;
        private bool redrawScheduled;
        private int redrawGeneration;
        private TimeSpan minRedrawInterval = TimeSpan.FromMilliseconds(DefaultFrameTimeMs);
        private ChartModel? attachedModel;
        private AxisBase? attachedXAxis;
        private AxisBase? attachedYAxis;
        private AxisBase? attachedYAxisSecondary;
        private bool isPainting;
        private int crossThreadRedrawQueued;

        /// <summary>
        /// Identifies the <see cref="Model"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ModelProperty =
            DependencyProperty.Register(
                nameof(Model),
                typeof(ChartModel),
                typeof(FastChart),
                new PropertyMetadata(null, OnModelChanged));

        /// <summary>
        /// Identifies the <see cref="MaxRefreshRate"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty MaxRefreshRateProperty =
            DependencyProperty.Register(
                nameof(MaxRefreshRate),
                typeof(int),
                typeof(FastChart),
                new PropertyMetadata(DefaultRefreshRate, OnMaxRefreshRateChanged, CoerceMaxRefreshRate));

        /// <summary>
        /// Identifies the <see cref="UseGpu"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty UseGpuProperty =
            DependencyProperty.Register(
                nameof(UseGpu),
                typeof(bool),
                typeof(FastChart),
                new PropertyMetadata(false, OnUseGpuChanged));

        /// <summary>
        /// Identifies the <see cref="AutoFitOnLoad"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty AutoFitOnLoadProperty =
            DependencyProperty.Register(
                nameof(AutoFitOnLoad),
                typeof(bool),
                typeof(FastChart),
                new PropertyMetadata(true));

        /// <summary>
        /// Identifies the <see cref="UseDefaultBehaviors"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty UseDefaultBehaviorsProperty =
            DependencyProperty.Register(
                nameof(UseDefaultBehaviors),
                typeof(bool),
                typeof(FastChart),
                new PropertyMetadata(true));

        static FastChart()
        {
            DefaultStyleKeyProperty.OverrideMetadata(
                typeof(FastChart),
                new FrameworkPropertyMetadata(typeof(FastChart)));
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="FastChart"/> class.
        /// </summary>
        public FastChart()
        {
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        /// <summary>
        /// Raised when an exception occurs during Skia rendering instead of failing silently.
        /// </summary>
        public event EventHandler<Exception>? RenderError;

        /// <summary>
        /// Gets the underlying <see cref="SkiaChartRenderer"/> used by this control (e.g. to register custom series/annotation renderers).
        /// </summary>
        public SkiaChartRenderer Renderer => renderer;

        /// <summary>
        /// Maximum redraw rate (frames per second). Default 60. Clamped to [1, 240].
        /// </summary>
        public int MaxRefreshRate
        {
            get => (int)GetValue(MaxRefreshRateProperty);
            set => SetValue(MaxRefreshRateProperty, value);
        }

        /// <summary>
        /// Gets or sets the chart model to display. Redraws automatically when the model changes.
        /// </summary>
        public ChartModel? Model
        {
            get => (ChartModel?)GetValue(ModelProperty);
            set => SetValue(ModelProperty, value);
        }

        /// <summary>
        /// When true, renders through an OpenGL-backed <see cref="SKGLElement"/> surface;
        /// when false (default) renders through the CPU <see cref="SKElement"/> surface.
        /// </summary>
        public bool UseGpu
        {
            get => (bool)GetValue(UseGpuProperty);
            set => SetValue(UseGpuProperty, value);
        }

        /// <summary>
        /// Gets or sets whether the control calls <see cref="ChartModel.AutoFitDataRange"/> once when a model is first displayed.
        /// Set to <c>false</c> to preserve programmatic visible ranges configured before load. Default is <c>true</c>.
        /// </summary>
        public bool AutoFitOnLoad
        {
            get => (bool)GetValue(AutoFitOnLoadProperty);
            set => SetValue(AutoFitOnLoadProperty, value);
        }

        /// <summary>
        /// Gets or sets whether default interaction behaviors are installed when <see cref="ChartModel.Behaviors"/> is empty.
        /// Existing user-configured behaviors are never overwritten or augmented. Default is <c>true</c>.
        /// </summary>
        public bool UseDefaultBehaviors
        {
            get => (bool)GetValue(UseDefaultBehaviorsProperty);
            set => SetValue(UseDefaultBehaviorsProperty, value);
        }

        /// <summary>
        /// Builds the Skia surface (CPU or GPU, see <see cref="UseGpu"/>) inside the template host.
        /// </summary>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            DetachSurface();

            host = GetTemplateChild(PartHost) as Border;
            rasterElement = GetTemplateChild(PartSkia) as SKElement;
            if (host == null)
            {
                return;
            }

            CreateSurface();

            Focusable = true;
            KeyDown -= OnChartKeyDown;
            KeyDown += OnChartKeyDown;
        }

        /// <summary>
        /// Forces a redraw, e.g. after mutating series data directly. Prefer
        /// <see cref="ChartModel.Invalidate"/> from view models. Safe to call from any thread.
        /// </summary>
        public void Refresh()
        {
            RequestRedrawFromAnyThread();
        }

        private void CreateSurface()
        {
            if (host == null)
            {
                return;
            }

            if (UseGpu)
            {
                var gl = new SKGLElement
                {
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    VerticalAlignment = VerticalAlignment.Stretch
                };
                gl.PaintSurface += OnGlPaintSurface;
                host.Child = gl;
                surfaceElement = gl;
            }
            else
            {
                if (rasterElement == null)
                {
                    return;
                }

                rasterElement.PaintSurface += OnSkiaPaintSurface;
                if (!ReferenceEquals(host.Child, rasterElement))
                {
                    host.Child = rasterElement;
                }

                surfaceElement = rasterElement;
            }

            surfaceElement.MouseDown += OnSkiaMouseDown;
            surfaceElement.MouseMove += OnSkiaMouseMove;
            surfaceElement.MouseUp += OnSkiaMouseUp;
            surfaceElement.MouseLeave += OnSkiaMouseLeave;
            surfaceElement.MouseWheel += OnSkiaMouseWheel;
            surfaceElement.LostMouseCapture += OnSkiaLostMouseCapture;
            surfaceElement.Focusable = true;
        }

        private void DetachSurface()
        {
            if (surfaceElement == null)
            {
                return;
            }

            if (surfaceElement.IsMouseCaptured)
            {
                surfaceElement.ReleaseMouseCapture();
            }

            if (surfaceElement is SKGLElement gl)
            {
                gl.PaintSurface -= OnGlPaintSurface;
                if (host != null && ReferenceEquals(host.Child, gl))
                {
                    host.Child = null;
                }
            }
            else if (surfaceElement is SKElement sk)
            {
                sk.PaintSurface -= OnSkiaPaintSurface;
            }

            surfaceElement.MouseDown -= OnSkiaMouseDown;
            surfaceElement.MouseMove -= OnSkiaMouseMove;
            surfaceElement.MouseUp -= OnSkiaMouseUp;
            surfaceElement.MouseLeave -= OnSkiaMouseLeave;
            surfaceElement.MouseWheel -= OnSkiaMouseWheel;
            surfaceElement.LostMouseCapture -= OnSkiaLostMouseCapture;

            surfaceElement = null;
        }

        private static object CoerceMaxRefreshRate(DependencyObject d, object baseValue)
        {
            if (baseValue is int v)
            {
                if (v < MinRefreshRate)
                {
                    return MinRefreshRate;
                }

                if (v > MaxRefreshRateLimit)
                {
                    return MaxRefreshRateLimit;
                }

                return v;
            }

            return DefaultRefreshRate;
        }

        private static void OnMaxRefreshRateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is FastChart fc && e.NewValue is int fps && fps > 0)
            {
                fc.minRedrawInterval = TimeSpan.FromSeconds(1.0 / fps);
            }
        }

        private static void OnModelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var chart = (FastChart)d;
            chart.initializedForCurrentModel = false;
            if (chart.IsLoaded)
            {
                chart.AttachModel(e.NewValue as ChartModel);
                chart.InitializeChartIfNeeded();
            }

            chart.RequestRedraw();
        }

        private static void OnUseGpuChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is FastChart chart && chart.host != null)
            {
                chart.DetachSurface();
                chart.CreateSurface();
                chart.RequestRedraw(forceImmediate: true);
            }
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            AttachModel(Model);
            InitializeChartIfNeeded();
            RequestRedraw(forceImmediate: true);
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            redrawGeneration++;
            redrawScheduled = false;
            Interlocked.Exchange(ref crossThreadRedrawQueued, 0);
            DetachModel();
            renderer.ClearCaches();
            if (surfaceElement != null)
            {
                if (surfaceElement.IsMouseCaptured)
                {
                    surfaceElement.ReleaseMouseCapture();
                }

                surfaceElement.Cursor = null;
            }
        }

        private void AttachModel(ChartModel? model)
        {
            if (ReferenceEquals(attachedModel, model))
            {
                return;
            }

            DetachModel();
            if (model == null)
            {
                return;
            }

            attachedModel = model;
            model.PropertyChanged += OnModelPropertyChanged;
            model.Series.CollectionChanged += OnModelContentChanged;
            model.Annotations.CollectionChanged += OnModelContentChanged;
            model.Invalidated += OnModelInvalidated;
            AttachAxes();
        }

        private void DetachModel()
        {
            DetachAxes();
            if (attachedModel == null)
            {
                return;
            }

            attachedModel.PropertyChanged -= OnModelPropertyChanged;
            attachedModel.Series.CollectionChanged -= OnModelContentChanged;
            attachedModel.Annotations.CollectionChanged -= OnModelContentChanged;
            attachedModel.Invalidated -= OnModelInvalidated;
            attachedModel = null;
        }

        private void AttachAxes()
        {
            DetachAxes();
            if (attachedModel == null)
            {
                return;
            }

            attachedXAxis = attachedModel.XAxis as AxisBase;
            attachedYAxis = attachedModel.YAxis as AxisBase;
            attachedYAxisSecondary = attachedModel.YAxisSecondary as AxisBase;

            if (attachedXAxis != null)
            {
                attachedXAxis.VisibleRangeChanged += OnAxisVisibleRangeChanged;
            }

            if (attachedYAxis != null)
            {
                attachedYAxis.VisibleRangeChanged += OnAxisVisibleRangeChanged;
            }

            if (attachedYAxisSecondary != null)
            {
                attachedYAxisSecondary.VisibleRangeChanged += OnAxisVisibleRangeChanged;
            }
        }

        private void DetachAxes()
        {
            if (attachedXAxis != null)
            {
                attachedXAxis.VisibleRangeChanged -= OnAxisVisibleRangeChanged;
                attachedXAxis = null;
            }

            if (attachedYAxis != null)
            {
                attachedYAxis.VisibleRangeChanged -= OnAxisVisibleRangeChanged;
                attachedYAxis = null;
            }

            if (attachedYAxisSecondary != null)
            {
                attachedYAxisSecondary.VisibleRangeChanged -= OnAxisVisibleRangeChanged;
                attachedYAxisSecondary = null;
            }
        }

        private void OnModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (string.IsNullOrEmpty(e.PropertyName) ||
                e.PropertyName == nameof(ChartModel.XAxis) ||
                e.PropertyName == nameof(ChartModel.YAxis) ||
                e.PropertyName == nameof(ChartModel.YAxisSecondary))
            {
                if (Dispatcher.CheckAccess())
                {
                    AttachAxes();
                }
                else
                {
                    Dispatcher.BeginInvoke(new Action(AttachAxes));
                }
            }

            RequestRedrawFromAnyThread();
        }

        private void OnModelContentChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            RequestRedrawFromAnyThread();
        }

        private void OnModelInvalidated(object? sender, EventArgs e)
        {
            RequestRedrawFromAnyThread();
        }

        private void OnAxisVisibleRangeChanged(object? sender, EventArgs e)
        {
            RequestRedrawFromAnyThread();
        }

        private void RequestRedrawFromAnyThread()
        {
            if (Dispatcher.CheckAccess())
            {
                if (!isPainting)
                {
                    RequestRedraw();
                }

                return;
            }

            if (Interlocked.Exchange(ref crossThreadRedrawQueued, 1) == 1)
            {
                return;
            }

            Dispatcher.BeginInvoke(new Action(() =>
            {
                Interlocked.Exchange(ref crossThreadRedrawQueued, 0);
                RequestRedraw();
            }), DispatcherPriority.Background);
        }

        private void InitializeChartIfNeeded()
        {
            if (Model == null || initializedForCurrentModel)
            {
                return;
            }

            initializedForCurrentModel = true;

            if (AutoFitOnLoad)
            {
                Model.AutoFitDataRange();
            }

            if (UseDefaultBehaviors && Model.Behaviors.Count == 0)
            {
                behaviorManager.ConfigureDefaultBehaviors(Model.Behaviors);
            }
        }

        private void OnSkiaPaintSurface(object? sender, SKPaintSurfaceEventArgs e)
        {
            PaintChart(e.Surface, e.Info.Width, e.Info.Height);
        }

        private void OnGlPaintSurface(object? sender, SKPaintGLSurfaceEventArgs e)
        {
            PaintChart(e.Surface, e.Info.Width, e.Info.Height);
        }

        private void PaintChart(SKSurface surface, int width, int height)
        {
            if (width <= 0 || height <= 0)
            {
                return;
            }

            isPainting = true;
            var canvas = surface.Canvas;
            var saveCount = canvas.Save();
            try
            {
                if (Model == null)
                {
                    canvas.Clear(SKColors.Transparent);
                    return;
                }

                var logicalWidth = surfaceElement != null && surfaceElement.ActualWidth > 0 ? surfaceElement.ActualWidth : width;
                var logicalHeight = surfaceElement != null && surfaceElement.ActualHeight > 0 ? surfaceElement.ActualHeight : height;
                if (logicalWidth <= 0 || logicalHeight <= 0)
                {
                    return;
                }

                canvas.Scale((float)(width / logicalWidth), (float)(height / logicalHeight));
                renderer.Render(Model, canvas, Math.Max(1, (int)Math.Round(logicalWidth)), Math.Max(1, (int)Math.Round(logicalHeight)));
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"FastChart rendering error: {ex}");
                RenderError?.Invoke(this, ex);
            }
            finally
            {
                canvas.RestoreToCount(saveCount);
                isPainting = false;
            }
        }

        private void OnSkiaMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (surfaceElement == null)
            {
                return;
            }

            surfaceElement.Focus();
            var pos = e.GetPosition(surfaceElement);
            var ev = new InteractionEvent(
                PointerEventType.Down,
                e.ChangedButton switch
                {
                    MouseButton.Left => PointerButton.Left,
                    MouseButton.Middle => PointerButton.Middle,
                    MouseButton.Right => PointerButton.Right,
                    _ => PointerButton.None
                },
                BuildModifiers(),
                pos.X,
                pos.Y,
                0,
                surfaceElement.ActualWidth,
                surfaceElement.ActualHeight);

            if (RouteToBehaviors(ev))
            {
                if (Model?.InteractionState?.IsPanning == true || Model?.InteractionState?.ShowSelectionRect == true)
                {
                    surfaceElement.CaptureMouse();
                }

                RequestRedraw();
            }
        }

        private void OnSkiaMouseMove(object sender, MouseEventArgs e)
        {
            if (surfaceElement == null)
            {
                return;
            }

            var pos = e.GetPosition(surfaceElement);
            UpdateDataCoordsForTooltip(pos.X, pos.Y);

            var ev = new InteractionEvent(
                PointerEventType.Move,
                PointerButton.None,
                BuildModifiers(),
                pos.X,
                pos.Y,
                0,
                surfaceElement.ActualWidth,
                surfaceElement.ActualHeight);

            var handled = RouteToBehaviors(ev);
            surfaceElement.Cursor = Model?.InteractionState?.IsPanning == true ? Cursors.Hand : null;

            if (handled)
            {
                RequestRedraw();
            }
        }

        private void OnSkiaMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (surfaceElement == null)
            {
                return;
            }

            var pos = e.GetPosition(surfaceElement);
            var ev = new InteractionEvent(
                PointerEventType.Up,
                e.ChangedButton switch
                {
                    MouseButton.Left => PointerButton.Left,
                    MouseButton.Middle => PointerButton.Middle,
                    MouseButton.Right => PointerButton.Right,
                    _ => PointerButton.None
                },
                BuildModifiers(),
                pos.X,
                pos.Y,
                0,
                surfaceElement.ActualWidth,
                surfaceElement.ActualHeight);

            if (RouteToBehaviors(ev))
            {
                RequestRedraw();
            }

            if (surfaceElement.IsMouseCaptured &&
                Model?.InteractionState?.IsPanning != true &&
                Model?.InteractionState?.ShowSelectionRect != true)
            {
                surfaceElement.ReleaseMouseCapture();
            }

            if (Model?.InteractionState?.IsPanning != true)
            {
                surfaceElement.Cursor = null;
            }
        }

        private void OnSkiaMouseLeave(object sender, MouseEventArgs e)
        {
            if (surfaceElement == null)
            {
                return;
            }

            if (surfaceElement.IsMouseCaptured)
            {
                // Keep drag active while mouse is captured
                return;
            }

            var pos = e.GetPosition(surfaceElement);
            var ev = new InteractionEvent(
                PointerEventType.Leave,
                PointerButton.None,
                new PointerModifiers(),
                pos.X,
                pos.Y,
                0,
                surfaceElement.ActualWidth,
                surfaceElement.ActualHeight);

            if (RouteToBehaviors(ev))
            {
                RequestRedraw();
            }

            surfaceElement.Cursor = null;
        }

        private void OnSkiaLostMouseCapture(object sender, MouseEventArgs e)
        {
            if (surfaceElement == null)
            {
                return;
            }

            var ev = new InteractionEvent(
                PointerEventType.Leave,
                PointerButton.None,
                new PointerModifiers(),
                0,
                0,
                0,
                surfaceElement.ActualWidth,
                surfaceElement.ActualHeight);

            if (RouteToBehaviors(ev))
            {
                RequestRedraw();
            }

            surfaceElement.Cursor = null;
        }

        private void OnSkiaMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (surfaceElement == null)
            {
                return;
            }

            var pos = (sender is IInputElement el) ? Mouse.GetPosition(el) : e.GetPosition(surfaceElement);
            var ev = new InteractionEvent(
                PointerEventType.Wheel,
                PointerButton.None,
                BuildModifiers(),
                pos.X,
                pos.Y,
                e.Delta > 0 ? 1 : -1,
                surfaceElement.ActualWidth,
                surfaceElement.ActualHeight);

            if (RouteToBehaviors(ev))
            {
                RequestRedraw();
                e.Handled = true;
            }
        }

        private void OnSkiaKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Handled)
            {
                return;
            }

            if (e.Key == Key.Escape && Model?.InteractionState != null && Model.InteractionState.TooltipLocked)
            {
                Model.InteractionState.TooltipLocked = false;
                Model.InteractionState.TooltipAnchorX = null;
                Model.InteractionState.TooltipSeries.Clear();
                Model.InteractionState.TooltipText = null;
                RequestRedraw();
                e.Handled = true;
                return;
            }

            if (surfaceElement != null)
            {
                var key = e.Key == Key.System ? e.SystemKey : e.Key;
                var ev = new InteractionEvent(
                    PointerEventType.KeyDown,
                    PointerButton.None,
                    BuildModifiers(),
                    0,
                    0,
                    0,
                    surfaceElement.ActualWidth,
                    surfaceElement.ActualHeight,
                    key.ToString());

                if (RouteToBehaviors(ev))
                {
                    RequestRedraw();
                    e.Handled = true;
                }
            }
        }

        private void OnChartKeyDown(object sender, KeyEventArgs e)
        {
            OnSkiaKeyDown(sender, e);
        }

        private static PointerModifiers BuildModifiers()
        {
            return new PointerModifiers
            {
                Ctrl = Keyboard.IsKeyDown(Key.LeftCtrl) || Keyboard.IsKeyDown(Key.RightCtrl),
                Shift = Keyboard.IsKeyDown(Key.LeftShift) || Keyboard.IsKeyDown(Key.RightShift),
                Alt = Keyboard.IsKeyDown(Key.LeftAlt) || Keyboard.IsKeyDown(Key.RightAlt)
            };
        }

        private void RequestRedraw(bool forceImmediate = false)
        {
            if (surfaceElement == null)
            {
                return;
            }

            if (forceImmediate)
            {
                redrawGeneration++;
                redrawScheduled = false;
                lastRedrawTimestamp = Stopwatch.GetTimestamp();
                surfaceElement.InvalidateVisual();
                return;
            }

            var nowTicks = Stopwatch.GetTimestamp();
            var elapsed = lastRedrawTimestamp == 0
                ? minRedrawInterval
                : TimeSpan.FromSeconds((double)(nowTicks - lastRedrawTimestamp) / Stopwatch.Frequency);

            if (elapsed >= minRedrawInterval && !redrawScheduled)
            {
                redrawScheduled = true;
                var gen = ++redrawGeneration;
                surfaceElement.Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (!IsLoaded || gen != redrawGeneration)
                    {
                        return;
                    }

                    redrawScheduled = false;
                    lastRedrawTimestamp = Stopwatch.GetTimestamp();
                    surfaceElement?.InvalidateVisual();
                }), DispatcherPriority.Background);
            }
            else if (!redrawScheduled)
            {
                var delay = minRedrawInterval - elapsed;
                if (delay < TimeSpan.FromMilliseconds(1))
                {
                    delay = TimeSpan.FromMilliseconds(1);
                }

                redrawScheduled = true;
                var gen = ++redrawGeneration;
                _ = ScheduleDelayedRedraw(delay, gen);
            }
        }

        private async Task ScheduleDelayedRedraw(TimeSpan delay, int generation)
        {
            try
            {
                await Task.Delay(delay).ConfigureAwait(true);
            }
            catch
            {
                if (generation == redrawGeneration)
                {
                    redrawScheduled = false;
                }

                return;
            }

            if (!IsLoaded || generation != redrawGeneration || surfaceElement == null)
            {
                return;
            }

            lastRedrawTimestamp = Stopwatch.GetTimestamp();
            redrawScheduled = false;
            surfaceElement.InvalidateVisual();
        }

        private bool RouteToBehaviors(InteractionEvent ev)
        {
            if (Model == null)
            {
                return false;
            }

            var handled = false;
            for (var i = 0; i < Model.Behaviors.Count; i++)
            {
                handled |= Model.Behaviors[i].OnEvent(Model, ev);
            }

            return handled;
        }

        private void UpdateDataCoordsForTooltip(double pixelX, double pixelY)
        {
            if (surfaceElement == null || Model == null)
            {
                return;
            }

            if (!ValidationHelper.AreValidCoordinates(pixelX, pixelY))
            {
                return;
            }

            var area = PlotLayout.Compute(Model, surfaceElement.ActualWidth, surfaceElement.ActualHeight);
            if (area.IsEmpty)
            {
                return;
            }

            var plotW = area.Width;
            var plotH = area.Height;
            var px = ClampValue(pixelX - area.Left, 0, plotW);
            var py = ClampValue(pixelY - area.Top, 0, plotH);
            var xr = Model.XAxis.VisibleRange;
            var yr = Model.YAxis.VisibleRange;

            if (!ValidationHelper.IsValidRange(xr) || !ValidationHelper.IsValidRange(yr))
            {
                return;
            }

            var x = AxisCoordinates.FromNormalized(Model.XAxis, px / plotW);
            var y = AxisCoordinates.FromNormalized(Model.YAxis, 1 - (py / plotH));

            if (!ValidationHelper.AreValidCoordinates(x, y))
            {
                return;
            }

            Model.InteractionState ??= new InteractionState();
            Model.InteractionState.DataX = x;
            Model.InteractionState.DataY = y;
        }

        private static double ClampValue(double value, double min, double max)
        {
            if (value < min)
            {
                return min;
            }

            if (value > max)
            {
                return max;
            }

            return value;
        }
    }
}
