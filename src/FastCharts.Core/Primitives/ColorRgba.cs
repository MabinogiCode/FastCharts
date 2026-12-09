namespace FastCharts.Core.Primitives
{
    /// <summary>
    /// Immutable 8-bit-per-channel RGBA color.
    /// </summary>
    /// <param name="r">Red, 0-255.</param>
    /// <param name="g">Green, 0-255.</param>
    /// <param name="b">Blue, 0-255.</param>
    /// <param name="a">Alpha, 0 (transparent) to 255 (opaque).</param>
    public readonly struct ColorRgba(byte r, byte g, byte b, byte a = 255)
    {
        /// <summary>
        /// Gets the red channel.
        /// </summary>
        public byte R { get; } = r;
        /// <summary>
        /// Gets the green channel.
        /// </summary>
        public byte G { get; } = g;
        /// <summary>
        /// Gets the blue channel.
        /// </summary>
        public byte B { get; } = b;
        /// <summary>
        /// Gets the alpha channel (255 = opaque).
        /// </summary>
        public byte A { get; } = a;
    }
}
