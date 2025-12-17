using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Http;
using System.Web.Http.Dependencies;

namespace DatabaseInfoService.Hosting
{
    internal sealed class SimpleDependencyResolver : IDependencyResolver
    {
        private readonly IDictionary<Type, Func<object>> _registrations;

        public SimpleDependencyResolver()
        {
            _registrations = new Dictionary<Type, Func<object>>();
        }

        private SimpleDependencyResolver(IDictionary<Type, Func<object>> registrations)
        {
            _registrations = registrations;
        }

        public SimpleDependencyResolver Register<TService>(Func<TService> factory)
        {
            if (factory == null)
            {
                throw new ArgumentNullException(nameof(factory));
            }

            _registrations[typeof(TService)] = () => factory();
            return this;
        }

        public object GetService(Type serviceType)
        {
            if (serviceType == null)
            {
                return null;
            }

            if (_registrations.TryGetValue(serviceType, out var factory))
            {
                return factory();
            }

            if (typeof(ApiController).IsAssignableFrom(serviceType))
            {
                return CreateUsingConstructorInjection(serviceType);
            }

            return null;
        }

        public IEnumerable<object> GetServices(Type serviceType)
        {
            var service = GetService(serviceType);
            if (service == null)
            {
                return Array.Empty<object>();
            }

            return new[] { service };
        }

        public IDependencyScope BeginScope()
        {
            return new SimpleDependencyResolver(_registrations);
        }

        public void Dispose()
        {
        }

        private object CreateUsingConstructorInjection(Type serviceType)
        {
            var constructors = serviceType.GetConstructors();
            foreach (var constructor in constructors.OrderBy(c => c.GetParameters().Length))
            {
                var parameters = constructor.GetParameters();
                var arguments = new object[parameters.Length];
                var canCreate = true;

                for (var i = 0; i < parameters.Length; i++)
                {
                    var dependency = GetService(parameters[i].ParameterType);
                    if (dependency == null)
                    {
                        canCreate = false;
                        break;
                    }

                    arguments[i] = dependency;
                }

                if (canCreate)
                {
                    return constructor.Invoke(arguments);
                }
            }

            return null;
        }
    }
}
