using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace FastCharts.Wpf.Contracts
{
    /// <summary>
    /// Line series with optional per-series style overrides. A <c>null</c> style value means
    /// "use the chart default"; changing any style property raises <see cref="PropertyChanged"/>.
    /// </summary>
    public class LineSeries : IReadOnlyLineSeries, INotifyPropertyChanged
    {
        private Brush? stroke;
        private double? strokeThickness;
        private bool? showPoints;
        private bool? drawLines;
        private double? pointSize;
        private Brush? pointFill;

        /// <summary>
        /// Initializes a new instance of the <see cref="LineSeries"/> class.
        /// </summary>
        /// <param name="x">X coordinates of the points.</param>
        /// <param name="y">Y coordinates of the points, parallel to <paramref name="x"/>.</param>
        /// <param name="name">Series name shown in the legend.</param>
        public LineSeries(double[] x, double[] y, string name = "")
        {
            X = x;
            Y = y;
            Name = name;
        }

        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <inheritdoc />
        public double[] X { get; }

        /// <inheritdoc />
        public double[] Y { get; }

        /// <inheritdoc />
        public string Name { get; }

        /// <summary>Gets or sets the line brush, or <c>null</c> to use the chart default.</summary>
        public Brush? Stroke
        {
            get => stroke;
            set
            {
                stroke = value;
                Raise();
            }
        }

        /// <summary>Gets or sets the line thickness, or <c>null</c> to use the chart default.</summary>
        public double? StrokeThickness
        {
            get => strokeThickness;
            set
            {
                strokeThickness = value;
                Raise();
            }
        }

        /// <summary>Gets or sets whether point markers are drawn, or <c>null</c> to use the chart default.</summary>
        public bool? ShowPoints
        {
            get => showPoints;
            set
            {
                showPoints = value;
                Raise();
            }
        }

        /// <summary>Gets or sets whether the connecting line is drawn, or <c>null</c> to use the chart default.</summary>
        public bool? DrawLines
        {
            get => drawLines;
            set
            {
                drawLines = value;
                Raise();
            }
        }

        /// <summary>Gets or sets the marker size, or <c>null</c> to use the chart default.</summary>
        public double? PointSize
        {
            get => pointSize;
            set
            {
                pointSize = value;
                Raise();
            }
        }

        /// <summary>Gets or sets the marker fill brush, or <c>null</c> to use the chart default.</summary>
        public Brush? PointFill
        {
            get => pointFill;
            set
            {
                pointFill = value;
                Raise();
            }
        }

        private void Raise([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
