using System;
using System.Collections.Generic;

namespace FastCharts.Core.DependencyInjection
{
    /// <summary>
    /// Simple implementation of an IoC container.
    /// </summary>
    public class SimpleServiceContainer : IServiceContainer
    {
        private readonly Dictionary<Type, ServiceDescriptor> _services = new();
        private readonly Dictionary<Type, object> _singletonInstances = new();

        /// <inheritdoc />
        public void RegisterSingleton<TInterface, TImplementation>()
            where TImplementation : class, TInterface
        {
            _services[typeof(TInterface)] = new ServiceDescriptor
            {
                ServiceType = typeof(TInterface),
                ImplementationType = typeof(TImplementation),
                Lifetime = ServiceLifetime.Singleton
            };
        }

        /// <inheritdoc />
        public void RegisterTransient<TInterface, TImplementation>()
            where TImplementation : class, TInterface
        {
            _services[typeof(TInterface)] = new ServiceDescriptor
            {
                ServiceType = typeof(TInterface),
                ImplementationType = typeof(TImplementation),
                Lifetime = ServiceLifetime.Transient
            };
        }

        /// <inheritdoc />
        public void RegisterInstance<T>(T instance)
        {
            if (instance is null)
            {
                throw new ArgumentNullException(nameof(instance));
            }

            _services[typeof(T)] = new ServiceDescriptor
            {
                ServiceType = typeof(T),
                Instance = instance,
                Lifetime = ServiceLifetime.Instance
            };
        }

        /// <inheritdoc />
        public T Resolve<T>()
        {
            return (T)Resolve(typeof(T));
        }

        /// <inheritdoc />
        public object Resolve(Type type)
        {
            if (!_services.TryGetValue(type, out var descriptor))
            {
                throw new InvalidOperationException($"Service of type {type.Name} is not registered.");
            }

            return descriptor.Lifetime switch
            {
                ServiceLifetime.Instance => descriptor.Instance!,
                ServiceLifetime.Singleton => GetOrCreateSingleton(descriptor),
                ServiceLifetime.Transient => CreateInstance(descriptor.ImplementationType!),
                _ => throw new InvalidOperationException($"Unknown service lifetime: {descriptor.Lifetime}")
            };
        }

        private object GetOrCreateSingleton(ServiceDescriptor descriptor)
        {
            if (_singletonInstances.TryGetValue(descriptor.ServiceType, out var instance))
            {
                return instance;
            }

            instance = CreateInstance(descriptor.ImplementationType!);
            _singletonInstances[descriptor.ServiceType] = instance;
            return instance;
        }

        private object CreateInstance(Type type)
        {
            var constructors = type.GetConstructors();
            if (constructors.Length == 0)
            {
                throw new InvalidOperationException($"Type {type.Name} has no public constructors.");
            }

            // Select the constructor with the most resolvable parameters
            System.Reflection.ConstructorInfo? bestConstructor = null;
            var maxResolvableParams = -1;

            foreach (var ctor in constructors)
            {
                var parameters = ctor.GetParameters();
                var resolvableCount = 0;

                foreach (var param in parameters)
                {
                    if (_services.ContainsKey(param.ParameterType))
                    {
                        resolvableCount++;
                    }
                }

                // Select constructor with all parameters resolvable and most parameters
                if (resolvableCount == parameters.Length && resolvableCount > maxResolvableParams)
                {
                    bestConstructor = ctor;
                    maxResolvableParams = resolvableCount;
                }
            }

            if (bestConstructor == null)
            {
                throw new InvalidOperationException(
                    $"Unable to find a suitable constructor for type {type.Name}. " +
                    "Ensure all constructor parameters are registered in the container.");
            }

            var ctorParameters = bestConstructor.GetParameters();
            var args = new object[ctorParameters.Length];

            for (var i = 0; i < ctorParameters.Length; i++)
            {
                args[i] = Resolve(ctorParameters[i].ParameterType);
            }

            return Activator.CreateInstance(type, args)!;
        }
    }
}