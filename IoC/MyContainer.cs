using IoC.Enum;
using IoC.Interface;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace IoC
{
    public class MyContainer : IMyContainer, IDisposable
    {
        private readonly Dictionary<Type, (ServiceLifetime Lifetime, Type ImplementationType)> _registrations = new();

        private readonly ConcurrentDictionary<Type, Lazy<object>> _singletons = new();

        private readonly List<IDisposable> _disposableSingletons = new();

        private bool _disposed;

        public MyContainer()
        {
            AddSingleton<IServiceProvider>(this);
            AddSingleton<IServiceScopeFactory>(new MyServiceScopeFactory(this));
        }

        public void AddTransient<TService, TImplementation>() where TImplementation : TService
        {
            _registrations[typeof(TService)] = (ServiceLifetime.Transient, typeof(TImplementation));
        }

        public void AddScoped<TService, TImplementation>() where TImplementation : TService
        {
            _registrations[typeof(TService)] = (ServiceLifetime.Scoped, typeof(TImplementation));
        }

        public void AddSingleton<TService, TImplementation>() where TImplementation : TService
        {
            _registrations[typeof(TService)] = (ServiceLifetime.Singleton, typeof(TImplementation));
        }

        public void AddSingleton<TService>(TService instance)
        {
            _registrations[typeof(TService)] = (ServiceLifetime.Singleton, instance.GetType());
            _singletons[typeof(TService)] = new Lazy<object>(() => instance);
        }

        internal (ServiceLifetime Lifetime, Type ImplementationType)? GetRegistration(Type serviceType)
        {
            return _registrations.TryGetValue(serviceType, out var reg) ? reg : null;
        }

        internal object CreateInstance(Type implementationType, IServiceProvider provider)
        {
            var constructors = implementationType.GetConstructors(BindingFlags.Public | BindingFlags.Instance);
            if (constructors.Length == 0)
                throw new InvalidOperationException($"Type {implementationType.Name} has no public constructor.");

            var constructor = constructors.OrderByDescending(c => c.GetParameters().Length).First();

            var parameters = constructor.GetParameters();
            var arguments = new object[parameters.Length];
            for (int i = 0; i < parameters.Length; i++)
            {
                var paramType = parameters[i].ParameterType;
                var arg = provider.GetService(paramType);
                if (arg == null)
                    throw new InvalidOperationException($"Cannot resolve parameter '{parameters[i].Name}' of type {paramType.Name} while creating {implementationType.Name}");
                arguments[i] = arg;
            }

            var instance = constructor.Invoke(arguments);
            return instance;
        }

        public object? GetService(Type serviceType)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(MyContainer));

            var registration = GetRegistration(serviceType);
            if (registration == null)
                return null;

            var (lifetime, implType) = registration.Value;

            if (lifetime == ServiceLifetime.Transient)
            {
                return CreateInstance(implType, this);
            }

            if (lifetime == ServiceLifetime.Singleton)
            {
                var lazy = _singletons.GetOrAdd(serviceType,
                    new Lazy<object>(() => CreateInstance(implType, this)));
                var instance = lazy.Value;
                if (instance is IDisposable d && !_disposableSingletons.Contains(d))
                    _disposableSingletons.Add(d);
                return instance;
            }

            throw new InvalidOperationException($"Cannot resolve scoped service {serviceType.Name} from root container. Create a scope first.");
        }

        public void Dispose()
        {
            if (_disposed) return;
            for (int i = _disposableSingletons.Count - 1; i >= 0; i--)
                _disposableSingletons[i].Dispose();
            _disposableSingletons.Clear();
            _singletons.Clear();
            _disposed = true;
        }
    }
}