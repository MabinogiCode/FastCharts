using System.Collections.Generic;

using FastCharts.Core.Abstractions;
using FastCharts.Core.Primitives;

namespace FastCharts.Core.Themes.BuiltIn
{
    /// <summary>
    /// Light theme (default): white background with dark axes and labels.
    /// </summary>
    public sealed class LightTheme : ITheme
    {
        /// <inheritdoc />
        public ColorRgba AxisColor
        {
            get { return new ColorRgba(153, 153, 153, 255); }
        }
        /// <inheritdoc />
        public ColorRgba GridColor
        {
            get { return new ColorRgba(80, 80, 80, 64); }
        }
        /// <inheritdoc />
        public ColorRgba LabelColor
        {
            get { return new ColorRgba(136, 136, 136, 255); }
        }
        /// <inheritdoc />
        public double AxisThickness
        {
            get { return 1; }
        }
        /// <inheritdoc />
        public double GridThickness
        {
            get { return 1; }
        }
        /// <inheritdoc />
        public double TickLength
        {
            get { return 5; }
        }
        /// <inheritdoc />
        public double LabelTextSize
        {
            get { return 12; }
        }
        /// <inheritdoc />
        public ColorRgba PrimarySeriesColor
        {
            get { return new ColorRgba(51, 153, 255, 255); }
        }
        /// <inheritdoc />
        public IReadOnlyList<ColorRgba> SeriesPalette
        {
            get { return Palette; }
        }
        private static readonly ColorRgba[] Palette =
        [
            new ColorRgba( 51, 153, 255),
            new ColorRgba(255, 128,  64),
            new ColorRgba( 60, 180,  90),
            new ColorRgba(220,  70, 140),
            new ColorRgba(155, 120, 255),
            new ColorRgba(255, 200,  60),
        ];
        /// <inheritdoc />
        public ColorRgba PlotBackgroundColor
        {
            get { return new ColorRgba(255, 255, 255); }
        }
        /// <inheritdoc />
        public ColorRgba SurfaceBackgroundColor
        {
            get { return new ColorRgba(255, 255, 255); }
        }
    }
}
