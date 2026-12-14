using System;
using FastCharts.Core.Primitives;
using FastCharts.Core.Utilities;

namespace FastCharts.Core.Series
{
    /// <summary>
    /// Base class for all series types. Holds common metadata used by renderers.
    /// </summary>
    public abstract class SeriesBase : ISeries
    {
        private string? _title;
        private bool _isVisible;
        private int _zIndex;
        private int? _paletteIndex;
        private ColorRgba? _color;
        private double _strokeThickness;
        private int _yAxisIndex;

        /// <summary>
        /// Display name (for legends, tooltips).
        /// </summary>
        public string? Title
        {
            get => _title;
            set
            {
                if (_title == value)
                {
                    return;
                }

                _title = value;
                NotifyChanged();
            }
        }

        /// <summary>
        /// Whether the series is visible. Renderers should skip drawing when false.
        /// </summary>
        public bool IsVisible
        {
            get => _isVisible;
            set
            {
                if (_isVisible == value)
                {
                    return;
                }

                _isVisible = value;
                NotifyChanged();
            }
        }

        /// <summary>
        /// Z-order hint. Higher values should be drawn after lower ones.
        /// </summary>
        public int ZIndex
        {
            get => _zIndex;
            set
            {
                if (_zIndex == value)
                {
                    return;
                }

                _zIndex = value;
                NotifyChanged();
            }
        }

        /// <summary>
        /// Optional fixed palette index to pick a color deterministically.
        /// If null, renderer chooses sequentially.
        /// </summary>
        public int? PaletteIndex
        {
            get => _paletteIndex;
            set
            {
                if (_paletteIndex == value)
                {
                    return;
                }

                _paletteIndex = value;
                NotifyChanged();
            }
        }

        /// <summary>
        /// Optional explicit series color. When set, takes precedence over <see cref="PaletteIndex"/> and the theme palette.
        /// </summary>
        public ColorRgba? Color
        {
            get => _color;
            set
            {
                if (Nullable.Equals(_color, value))
                {
                    return;
                }

                _color = value;
                NotifyChanged();
            }
        }

        /// <summary>
        /// Line/outline thickness in pixels (when applicable).
        /// </summary>
        public double StrokeThickness
        {
            get => _strokeThickness;
            set
            {
                if (DoubleUtils.AreExact(_strokeThickness, value))
                {
                    return;
                }

                _strokeThickness = value;
                NotifyChanged();
            }
        }

        /// <summary>
        /// Tag object for app-specific metadata.
        /// </summary>
        public object? Tag { get; set; }

        /// <summary>
        /// Indicates which Y axis this series should use (0 = primary, 1 = secondary). Defaults to 0.
        /// </summary>
        public int YAxisIndex
        {
            get => _yAxisIndex;
            set
            {
                if (_yAxisIndex == value)
                {
                    return;
                }

                _yAxisIndex = value;
                NotifyChanged();
            }
        }

        /// <summary>
        /// Series has no data to render.
        /// </summary>
        public abstract bool IsEmpty { get; }

        /// <summary>
        /// Lock guarding the series data. Mutations made through the series API take it, and
        /// renderers/behaviors hold it while reading, so points can be produced on a background
        /// thread while the UI renders. Take it yourself when editing <c>Data</c> directly from
        /// another thread (then call <see cref="NotifyChanged"/> after releasing it).
        /// </summary>
        public object SyncRoot { get; } = new object();

        /// <summary>
        /// Raised when the series content changed and hosts should redraw (points appended,
        /// data replaced by a binding, visual properties updated, ...). May be raised from a background thread.
        /// </summary>
        public event EventHandler? Changed;

        /// <summary>
        /// Signals that the series content changed so hosting charts redraw. Mutations made
        /// through the series API call it automatically. It only requests a redraw: after editing a
        /// <c>LineSeries.Data</c> list directly, call <c>LineSeries.InvalidateCache</c> instead (it also bumps the geometry cache version).
        /// </summary>
        public void NotifyChanged()
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SeriesBase"/> class: visible, z-index 0, stroke thickness 1.5.
        /// </summary>
        protected SeriesBase()
        {
            _title = null;
            _isVisible = true;
            _zIndex = 0;
            _paletteIndex = null;
            _color = null;
            _strokeThickness = 1.5;
            Tag = null;
        }
    }
}
