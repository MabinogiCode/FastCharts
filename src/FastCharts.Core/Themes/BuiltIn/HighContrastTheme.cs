using System.Collections.Generic;

using FastCharts.Core.Abstractions;
using FastCharts.Core.Primitives;

namespace FastCharts.Core.Themes.BuiltIn
{
    /// <summary>
    /// High-contrast theme: black background, bright saturated series colors,
    /// thicker axes for accessibility.
    /// </summary>
    public sealed class HighContrastTheme : ITheme
    {
        private static readonly ColorRgba[] Palette =
        [
            new ColorRgba(255, 255,   0), // yellow
            new ColorRgba(  0, 255, 255), // cyan
            new ColorRgba(255,   0, 255), // magenta
            new ColorRgba(  0, 255,   0), // green
            new ColorRgba(255, 128,   0), // orange
            new ColorRgba(255, 255, 255), // white
        ];

        /// <inheritdoc />
        public ColorRgba AxisColor => new ColorRgba(255, 255, 255, 255);

        /// <inheritdoc />
        public ColorRgba GridColor => new ColorRgba(255, 255, 255, 80);

        /// <inheritdoc />
        public ColorRgba LabelColor => new ColorRgba(255, 255, 255, 255);

        /// <inheritdoc />
        public double AxisThickness => 2;

        /// <inheritdoc />
        public double GridThickness => 1;

        /// <inheritdoc />
        public double TickLength => 6;

        /// <inheritdoc />
        public double LabelTextSize => 13;

        /// <inheritdoc />
        public ColorRgba PrimarySeriesColor => new ColorRgba(255, 255, 0, 255);

        /// <inheritdoc />
        public IReadOnlyList<ColorRgba> SeriesPalette => Palette;

        /// <inheritdoc />
        public ColorRgba PlotBackgroundColor => new ColorRgba(0, 0, 0);

        /// <inheritdoc />
        public ColorRgba SurfaceBackgroundColor => new ColorRgba(0, 0, 0);
    }
}
