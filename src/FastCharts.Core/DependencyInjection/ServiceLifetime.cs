namespace FastCharts.Core.DependencyInjection
{
    /// <summary>
    /// Lifetime of a registered service.
    /// </summary>
    public enum ServiceLifetime
    {
        /// <summary>
        /// A new instance is created for every resolution.
        /// </summary>
        Transient,
        /// <summary>
        /// One instance is created lazily and shared.
        /// </summary>
        Singleton,
        /// <summary>
        /// A pre-built instance supplied by the caller.
        /// </summary>
        Instance
    }
}