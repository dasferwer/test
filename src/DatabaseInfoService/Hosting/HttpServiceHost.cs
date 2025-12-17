using System;
using System.Threading.Tasks;
using System.Web.Http.SelfHost;
using DatabaseInfoService.App_Start;
using DatabaseInfoService.Controllers;
using DatabaseInfoService.Infrastructure;

namespace DatabaseInfoService.Hosting
{
    internal sealed class HttpServiceHost : IDisposable
    {
        private readonly HttpSelfHostServer _server;
        private bool _isStarted;

        public HttpServiceHost(string baseAddress, ConnectionManager connectionManager)
        {
            if (string.IsNullOrWhiteSpace(baseAddress))
            {
                throw new ArgumentException("Base address must be provided.", nameof(baseAddress));
            }

            if (connectionManager == null)
            {
                throw new ArgumentNullException(nameof(connectionManager));
            }

            var configuration = new HttpSelfHostConfiguration(baseAddress);
            RouteConfig.Register(configuration);

            var resolver = new SimpleDependencyResolver()
                .Register(() => connectionManager)
                .Register(() => new ConnectionController(connectionManager));

            configuration.DependencyResolver = resolver;

            _server = new HttpSelfHostServer(configuration);
        }

        public async Task StartAsync()
        {
            if (_isStarted)
            {
                return;
            }

            await _server.OpenAsync().ConfigureAwait(false);
            _isStarted = true;
        }

        public async Task StopAsync()
        {
            if (!_isStarted)
            {
                return;
            }

            await _server.CloseAsync().ConfigureAwait(false);
            _isStarted = false;
        }

        public void Dispose()
        {
            StopAsync().GetAwaiter().GetResult();
            _server.Dispose();
        }
    }
}
