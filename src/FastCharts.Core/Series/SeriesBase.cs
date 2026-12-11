using System;

namespace FastCharts.Core.Series
{
    /// <summary>
    /// Base class for all series types. Holds common metadata used by renderers.
    /// </summary>
    public abstract class SeriesBase
    {
        /// <summary>
        /// Display name (for legends, tooltips).
        /// </summary>
        public string? Title { get; set; }

        /// <summary>
        /// Whether the series is visible. Renderers should skip drawing when false.
        /// </summary>
        public bool IsVisible { get; set; }

        /// <summary>
        /// Z-order hint. Higher values should be drawn after lower ones.
        /// </summary>
        public int ZIndex { get; set; }

        /// <summary>
        /// Optional fixed palette index to pick a color deterministically.
        /// If null, renderer chooses sequentially.
        /// </summary>
        public int? PaletteIndex { get; set; }

        /// <summary>
        /// Line/outline thickness in pixels (when applicable).
        /// </summary>
        public double StrokeThickness { get; set; }

        /// <summary>
        /// Tag object for app-specific metadata.
        /// </summary>
        public object? Tag { get; set; }

        /// <summary>
        /// Indicates which Y axis this series should use (0 = primary, 1 = secondary). Defaults to 0.
        /// </summary>
        public int YAxisIndex { get; set; }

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
        /// data replaced by a binding, ...). May be raised from a background thread.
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
            Title = null;
            IsVisible = true;
            ZIndex = 0;
            PaletteIndex = null;
            StrokeThickness = 1.5;
            Tag = null;
        }
    }
}
