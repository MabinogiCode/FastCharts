using System.Windows;
using System.Windows.Media;
namespace FastCharts.Wpf.Axes
{
    /// <summary>
    /// Declarative WPF description of an axis (position, visibility, ticks, labels, grid and stroke styling)
    /// exposed as dependency properties so it can be styled and bound from XAML.
    /// </summary>
    public sealed class ChartAxis : DependencyObject
    {
        /// <summary>
        /// Creates an axis with the default styling for the given side. Horizontal axes aim for a tick every 80 px, vertical ones every 50 px.
        /// </summary>
        public static ChartAxis CreateDefault(AxisPosition pos)
        {
            return new ChartAxis
            {
                Position = pos,
                IsVisible = true,
                ShowTicks = true,
                ShowLabels = true,
                ShowGrid = false,
                Thickness = 1.0,
                Stroke = Brushes.Gray,
                TickLength = 4.0,
                TickThickness = 1.0,
                TickStroke = Brushes.Gray,
                LabelBrush = Brushes.Gray,
                LabelFontSize = 12.0,
                LabelFormat = "G",
                DesiredPixelStep = pos is AxisPosition.Bottom or AxisPosition.Top ? 80.0 : 50.0,
                MajorStep = 0.0,
                GridStroke = Brushes.Gainsboro,
                GridThickness = 0.5,
                LabelRotation = 0.0
            };
        }
        /// <summary>
        /// Identifies the <see cref="Position"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty PositionProperty = DependencyProperty.Register(nameof(Position), typeof(AxisPosition), typeof(ChartAxis), new FrameworkPropertyMetadata(AxisPosition.Bottom, FrameworkPropertyMetadataOptions.AffectsRender));
        /// <summary>
        /// Gets or sets the side of the plot area on which the axis is drawn.
        /// </summary>
        public AxisPosition Position { get => (AxisPosition)GetValue(PositionProperty); set => SetValue(PositionProperty, value); }
        /// <summary>
        /// Identifies the <see cref="IsVisible"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty IsVisibleProperty = DependencyProperty.Register(nameof(IsVisible), typeof(bool), typeof(ChartAxis), new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));
        /// <summary>
        /// Gets or sets whether the axis is drawn at all.
        /// </summary>
        public bool IsVisible { get => (bool)GetValue(IsVisibleProperty); set => SetValue(IsVisibleProperty, value); }
        /// <summary>
        /// Identifies the <see cref="ShowTicks"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ShowTicksProperty = DependencyProperty.Register(nameof(ShowTicks), typeof(bool), typeof(ChartAxis), new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));
        /// <summary>
        /// Gets or sets whether tick marks are drawn.
        /// </summary>
        public bool ShowTicks { get => (bool)GetValue(ShowTicksProperty); set => SetValue(ShowTicksProperty, value); }
        /// <summary>
        /// Identifies the <see cref="ShowLabels"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ShowLabelsProperty = DependencyProperty.Register(nameof(ShowLabels), typeof(bool), typeof(ChartAxis), new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));
        /// <summary>
        /// Gets or sets whether tick labels are drawn.
        /// </summary>
        public bool ShowLabels { get => (bool)GetValue(ShowLabelsProperty); set => SetValue(ShowLabelsProperty, value); }
        /// <summary>
        /// Identifies the <see cref="LabelFormat"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty LabelFormatProperty = DependencyProperty.Register(nameof(LabelFormat), typeof(string), typeof(ChartAxis), new FrameworkPropertyMetadata("G", FrameworkPropertyMetadataOptions.AffectsRender));
        /// <summary>
        /// Gets or sets the .NET format string applied to tick values (default <c>"G"</c>).
        /// </summary>
        public string LabelFormat { get => (string)GetValue(LabelFormatProperty); set => SetValue(LabelFormatProperty, value); }
        /// <summary>
        /// Identifies the <see cref="LabelBrush"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty LabelBrushProperty = DependencyProperty.Register(nameof(LabelBrush), typeof(Brush), typeof(ChartAxis), new FrameworkPropertyMetadata(Brushes.Gray, FrameworkPropertyMetadataOptions.AffectsRender));
        /// <summary>
        /// Gets or sets the brush used for tick labels.
        /// </summary>
        public Brush LabelBrush { get => (Brush)GetValue(LabelBrushProperty); set => SetValue(LabelBrushProperty, value); }
        /// <summary>
        /// Identifies the <see cref="LabelFontSize"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty LabelFontSizeProperty = DependencyProperty.Register(nameof(LabelFontSize), typeof(double), typeof(ChartAxis), new FrameworkPropertyMetadata(12.0, FrameworkPropertyMetadataOptions.AffectsRender));
        /// <summary>
        /// Gets or sets the tick label font size.
        /// </summary>
        public double LabelFontSize { get => (double)GetValue(LabelFontSizeProperty); set => SetValue(LabelFontSizeProperty, value); }
        /// <summary>
        /// Identifies the <see cref="LabelRotation"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty LabelRotationProperty = DependencyProperty.Register(nameof(LabelRotation), typeof(double), typeof(ChartAxis), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
        /// <summary>
        /// Gets or sets the tick label rotation in degrees.
        /// </summary>
        public double LabelRotation { get => (double)GetValue(LabelRotationProperty); set => SetValue(LabelRotationProperty, value); }
        /// <summary>
        /// Identifies the <see cref="Stroke"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(nameof(Stroke), typeof(Brush), typeof(ChartAxis), new FrameworkPropertyMetadata(Brushes.Gray, FrameworkPropertyMetadataOptions.AffectsRender));
        /// <summary>
        /// Gets or sets the brush of the axis line.
        /// </summary>
        public Brush Stroke { get => (Brush)GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }
        /// <summary>
        /// Identifies the <see cref="Thickness"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ThicknessProperty = DependencyProperty.Register(nameof(Thickness), typeof(double), typeof(ChartAxis), new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));
        /// <summary>
        /// Gets or sets the thickness of the axis line.
        /// </summary>
        public double Thickness { get => (double)GetValue(ThicknessProperty); set => SetValue(ThicknessProperty, value); }
        /// <summary>
        /// Identifies the <see cref="TickLength"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty TickLengthProperty = DependencyProperty.Register(nameof(TickLength), typeof(double), typeof(ChartAxis), new FrameworkPropertyMetadata(4.0, FrameworkPropertyMetadataOptions.AffectsRender));
        /// <summary>
        /// Gets or sets the length of tick marks.
        /// </summary>
        public double TickLength { get => (double)GetValue(TickLengthProperty); set => SetValue(TickLengthProperty, value); }
        /// <summary>
        /// Identifies the <see cref="TickStroke"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty TickStrokeProperty = DependencyProperty.Register(nameof(TickStroke), typeof(Brush), typeof(ChartAxis), new FrameworkPropertyMetadata(Brushes.Gray, FrameworkPropertyMetadataOptions.AffectsRender));
        /// <summary>
        /// Gets or sets the brush of tick marks.
        /// </summary>
        public Brush TickStroke { get => (Brush)GetValue(TickStrokeProperty); set => SetValue(TickStrokeProperty, value); }
        /// <summary>
        /// Identifies the <see cref="TickThickness"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty TickThicknessProperty = DependencyProperty.Register(nameof(TickThickness), typeof(double), typeof(ChartAxis), new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));
        /// <summary>
        /// Gets or sets the thickness of tick marks.
        /// </summary>
        public double TickThickness { get => (double)GetValue(TickThicknessProperty); set => SetValue(TickThicknessProperty, value); }
        /// <summary>
        /// Identifies the <see cref="ShowGrid"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ShowGridProperty = DependencyProperty.Register(nameof(ShowGrid), typeof(bool), typeof(ChartAxis), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));
        /// <summary>
        /// Gets or sets whether grid lines are drawn for this axis.
        /// </summary>
        public bool ShowGrid { get => (bool)GetValue(ShowGridProperty); set => SetValue(ShowGridProperty, value); }
        /// <summary>
        /// Identifies the <see cref="GridStroke"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty GridStrokeProperty = DependencyProperty.Register(nameof(GridStroke), typeof(Brush), typeof(ChartAxis), new FrameworkPropertyMetadata(Brushes.Gainsboro, FrameworkPropertyMetadataOptions.AffectsRender));
        /// <summary>
        /// Gets or sets the brush of grid lines.
        /// </summary>
        public Brush GridStroke { get => (Brush)GetValue(GridStrokeProperty); set => SetValue(GridStrokeProperty, value); }
        /// <summary>
        /// Identifies the <see cref="GridThickness"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty GridThicknessProperty = DependencyProperty.Register(nameof(GridThickness), typeof(double), typeof(ChartAxis), new FrameworkPropertyMetadata(0.5, FrameworkPropertyMetadataOptions.AffectsRender));
        /// <summary>
        /// Gets or sets the thickness of grid lines.
        /// </summary>
        public double GridThickness { get => (double)GetValue(GridThicknessProperty); set => SetValue(GridThicknessProperty, value); }
        /// <summary>
        /// Identifies the <see cref="DesiredPixelStep"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty DesiredPixelStepProperty = DependencyProperty.Register(nameof(DesiredPixelStep), typeof(double), typeof(ChartAxis), new FrameworkPropertyMetadata(80.0, FrameworkPropertyMetadataOptions.AffectsRender));
        /// <summary>
        /// Gets or sets the target distance in pixels between two major ticks; the ticker picks a "nice" step close to it.
        /// </summary>
        public double DesiredPixelStep { get => (double)GetValue(DesiredPixelStepProperty); set => SetValue(DesiredPixelStepProperty, value); }
        /// <summary>
        /// Identifies the <see cref="MajorStep"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty MajorStepProperty = DependencyProperty.Register(nameof(MajorStep), typeof(double), typeof(ChartAxis), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
        /// <summary>
        /// Gets or sets a fixed major tick step in data units; <c>0</c> (default) lets the axis choose it automatically.
        /// </summary>
        public double MajorStep { get => (double)GetValue(MajorStepProperty); set => SetValue(MajorStepProperty, value); }
    }
}
