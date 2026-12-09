using FastCharts.Core.Primitives;

namespace FastCharts.Core.Colors
{
    /// <summary>
    /// Ready-made color gradients for heatmaps.
    /// </summary>
    public static class ColorGradients
    {
        /// <summary>
        /// Perceptually uniform dark purple to yellow ramp (viridis-like), the default.
        /// </summary>
        public static ColorGradient Viridis { get; } = new ColorGradient(new[]
        {
            new ColorStop(0.00, new ColorRgba(68, 1, 84)),
            new ColorStop(0.25, new ColorRgba(59, 82, 139)),
            new ColorStop(0.50, new ColorRgba(33, 145, 140)),
            new ColorStop(0.75, new ColorRgba(94, 201, 98)),
            new ColorStop(1.00, new ColorRgba(253, 231, 37))
        });

        /// <summary>
        /// Black, red, yellow, white "heat" ramp.
        /// </summary>
        public static ColorGradient Heat { get; } = new ColorGradient(new[]
        {
            new ColorStop(0.00, new ColorRgba(0, 0, 0)),
            new ColorStop(0.35, new ColorRgba(200, 30, 20)),
            new ColorStop(0.70, new ColorRgba(255, 200, 40)),
            new ColorStop(1.00, new ColorRgba(255, 255, 255))
        });

        /// <summary>
        /// Diverging blue, light gray, red ramp, suited to data centered on a neutral value.
        /// </summary>
        public static ColorGradient CoolWarm { get; } = new ColorGradient(new[]
        {
            new ColorStop(0.0, new ColorRgba(59, 76, 192)),
            new ColorStop(0.5, new ColorRgba(221, 221, 221)),
            new ColorStop(1.0, new ColorRgba(180, 4, 38))
        });

        /// <summary>
        /// Black to white ramp.
        /// </summary>
        public static ColorGradient Grayscale { get; } = new ColorGradient(new[]
        {
            new ColorStop(0.0, new ColorRgba(0, 0, 0)),
            new ColorStop(1.0, new ColorRgba(255, 255, 255))
        });
    }
}
