using System;

namespace FastCharts.Core.DependencyInjection
{
    /// <summary>
    /// Interface for a simple dependency injection container.
    /// </summary>
    public interface IServiceContainer
    {
        /// <summary>
        /// Registers an implementation created once, on first resolution, and shared afterwards.
        /// </summary>
        void RegisterSingleton<TInterface, TImplementation>()
            where TImplementation : class, TInterface;

        /// <summary>
        /// Registers an implementation created anew on every resolution.
        /// </summary>
        void RegisterTransient<TInterface, TImplementation>()
            where TImplementation : class, TInterface;

        /// <summary>
        /// Registers an existing instance.
        /// </summary>
        void RegisterInstance<T>(T instance);

        /// <summary>
        /// Resolves a registered service.
        /// </summary>
        T Resolve<T>();
        /// <summary>
        /// Resolves a registered service by type.
        /// </summary>
        object Resolve(Type type);
    }
}