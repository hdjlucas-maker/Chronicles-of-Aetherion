using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherion.Core
{
    /// <summary>
    /// Service locator pattern. Systems register themselves; consumers resolve via Get<T>().
    /// Avoids tight coupling between systems while keeping them easily accessible.
    /// </summary>
    public static class ServiceLocator
    {
        private static readonly Dictionary<Type, object> _services = new Dictionary<Type, object>();

        // ─── Registration ─────────────────────────────────────────────────────
        public static void Register<T>(T service) where T : class
        {
            var type = typeof(T);
            if (_services.ContainsKey(type))
            {
                Debug.LogWarning($"[ServiceLocator] Overwriting existing service: {type.Name}");
            }
            _services[type] = service;
            Debug.Log($"[ServiceLocator] Registered: {type.Name}");
        }

        public static void RegisterAs<TInterface, TImpl>(TImpl service)
            where TInterface : class
            where TImpl : class, TInterface
        {
            _services[typeof(TInterface)] = service;
        }

        public static void Unregister<T>() where T : class
        {
            _services.Remove(typeof(T));
        }

        // ─── Resolution ───────────────────────────────────────────────────────
        public static T Get<T>() where T : class
        {
            var type = typeof(T);
            if (_services.TryGetValue(type, out var service))
                return (T)service;

            // Fallback: search scene
            var found = UnityEngine.Object.FindFirstObjectByType(type) as T;
            if (found != null)
            {
                Register(found);
                return found;
            }

            Debug.LogError($"[ServiceLocator] Service not found: {type.Name}");
            return null;
        }

        public static bool TryGet<T>(out T service) where T : class
        {
            var type = typeof(T);
            if (_services.TryGetValue(type, out var obj))
            {
                service = (T)obj;
                return true;
            }
            service = null;
            return false;
        }

        public static bool IsRegistered<T>() where T : class
            => _services.ContainsKey(typeof(T));

        public static void Clear()
        {
            _services.Clear();
        }
    }

    /// <summary>
    /// Base class for systems that auto-register with the ServiceLocator.
    /// </summary>
    public abstract class AetherionSystem<T> : MonoBehaviour where T : AetherionSystem<T>
    {
        protected virtual void Awake()
        {
            ServiceLocator.Register(this as T);
        }

        protected virtual void OnDestroy()
        {
            ServiceLocator.Unregister<T>();
        }
    }
}
