namespace FastCharts.Core.Interaction
{
    /// <summary>
    /// Modifier keys held during a pointer event.
    /// </summary>
    public struct PointerModifiers
    {
        /// <summary>
        /// Gets or sets whether Ctrl is held.
        /// </summary>
        public bool Ctrl { get; set; }
        /// <summary>
        /// Gets or sets whether Shift is held.
        /// </summary>
        public bool Shift { get; set; }
        /// <summary>
        /// Gets or sets whether Alt is held.
        /// </summary>
        public bool Alt { get; set; }
    }
}
