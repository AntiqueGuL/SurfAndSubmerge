using System;
using System.Collections.Generic;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// Lightweight global registry that decouples consumers from concrete services.
    /// Systems resolve dependencies by contract (interface) rather than hard references,
    /// which keeps each system independent, swappable, and testable. No reflection,
    /// no allocations on lookup — cheap enough for mobile.
    /// </summary>
    public static class ServiceLocator
    {
        private static readonly Dictionary<Type, IGameService> Services = new();

        /// <summary>Registers <paramref name="service"/> under contract <typeparamref name="T"/>. Last registration wins.</summary>
        public static void Register<T>(T service) where T : class, IGameService
        {
            if (service == null)
                throw new ArgumentNullException(nameof(service));

            Services[typeof(T)] = service;
        }

        public static void Unregister<T>() where T : class, IGameService
        {
            Services.Remove(typeof(T));
        }

        /// <summary>Resolves the service for contract <typeparamref name="T"/>, or throws if missing.</summary>
        public static T Get<T>() where T : class, IGameService
        {
            if (Services.TryGetValue(typeof(T), out var service))
                return (T)service;

            throw new InvalidOperationException($"Service '{typeof(T).Name}' is not registered.");
        }

        public static bool TryGet<T>(out T service) where T : class, IGameService
        {
            if (Services.TryGetValue(typeof(T), out var found))
            {
                service = (T)found;
                return true;
            }

            service = null;
            return false;
        }

        public static bool IsRegistered<T>() where T : class, IGameService => Services.ContainsKey(typeof(T));

        public static void Clear() => Services.Clear();
    }
}
