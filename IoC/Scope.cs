using IoC.Enum;
using IoC.Interface;
using System.Collections.Concurrent;
using System.Data;

namespace IoC
{
    public class Scope : IServiceScope
    {
        private readonly MyContainer _root;          
        private readonly Dictionary<Type, object> _scopedCache = new();   
        private readonly List<IDisposable> _disposables = new();       
        private bool _disposed;

        public Scope(MyContainer root)
        {
            _root = root;
        }

        public object? GetService(Type serviceType)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(Scope));

            var registration = _root.GetRegistration(serviceType);
            if (registration == null) return null;

            var reg = registration.Value;

            switch (reg.Lifetime)
            {
                case ServiceLifetime.Scoped:
                    if(_scopedCache.TryGetValue(serviceType, out var value))
                        return value;
                    var instance = _root.CreateInstance(reg.ImplementationType, this);
                    _scopedCache[serviceType] = instance;
                    if (instance is IDisposable d)
                        _disposables.Add(d);
                    return instance;
                case ServiceLifetime.Transient:
                    return _root.CreateInstance(reg.ImplementationType, this);

                case ServiceLifetime.Singleton:
                    return _root.GetService(serviceType);

                default:
                    throw new InvalidOperationException("Unknown lifetime");
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            for (int i = _disposables.Count - 1; i >= 0; i--)
                _disposables[i].Dispose();
            _disposables.Clear();
            _scopedCache.Clear();
            _disposed = true;
        }
    }
}
