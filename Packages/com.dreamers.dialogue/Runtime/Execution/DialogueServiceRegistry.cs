using System;
using System.Collections.Generic;

namespace Dreamers.Dialogue.Execution
{
    public sealed class DialogueServiceRegistry
    {
        private readonly Dictionary<Type, object> _services = new Dictionary<Type, object>();

        public void Register<TService>(TService service) where TService : class
        {
            if (service == null)
            {
                throw new ArgumentNullException(nameof(service));
            }

            _services[typeof(TService)] = service;
        }

        public bool TryGet<TService>(out TService service) where TService : class
        {
            if (_services.TryGetValue(typeof(TService), out var registeredService))
            {
                service = (TService)registeredService;
                return true;
            }

            service = null;
            return false;
        }

        public TService GetRequired<TService>() where TService : class
        {
            if (!TryGet<TService>(out var service))
            {
                throw new InvalidOperationException($"No service of type {typeof(TService).FullName} is registered.");
            }

            return service;
        }
    }
}