using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using DatabaseInfoClient.Models;
using Newtonsoft.Json;

namespace DatabaseInfoClient.Services
{
    public sealed class DatabaseInfoServiceClient : IDisposable
    {
        private readonly HttpClient _httpClient;
        private bool _disposed;

        public DatabaseInfoServiceClient()
        {
            _httpClient = new HttpClient();
        }

        public async Task<ServiceResponse> OpenConnectionAsync(string baseAddress, string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("Connection string must be provided.", nameof(connectionString));
            }

            var payload = JsonConvert.SerializeObject(new { ConnectionString = connectionString });
            var response = await _httpClient.PostAsync(
                    BuildUri(baseAddress, "api/connection/open"),
                    new StringContent(payload, Encoding.UTF8, "application/json"))
                .ConfigureAwait(false);

            return await ReadResponseAsync(response).ConfigureAwait(false);
        }

        public async Task<ServiceResponse> GetSqlVersionAsync(string baseAddress)
        {
            var response = await _httpClient.GetAsync(
                    BuildUri(baseAddress, "api/connection/version"))
                .ConfigureAwait(false);

            return await ReadResponseAsync(response).ConfigureAwait(false);
        }

        public async Task<ServiceResponse> CloseConnectionAsync(string baseAddress)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, BuildUri(baseAddress, "api/connection/close"))
            {
                Content = new StringContent(string.Empty, Encoding.UTF8, "application/json")
            };

            var response = await _httpClient.SendAsync(request).ConfigureAwait(false);
            return await ReadResponseAsync(response).ConfigureAwait(false);
        }

        private static Uri BuildUri(string baseAddress, string relativePath)
        {
            if (string.IsNullOrWhiteSpace(baseAddress))
            {
                throw new ArgumentException("Base address must be provided.", nameof(baseAddress));
            }

            if (string.IsNullOrWhiteSpace(relativePath))
            {
                throw new ArgumentException("Relative path must be provided.", nameof(relativePath));
            }

            var normalizedBase = baseAddress.EndsWith("/") ? baseAddress : baseAddress + "/";
            var baseUri = new Uri(normalizedBase, UriKind.Absolute);
            return new Uri(baseUri, relativePath);
        }

        private static async Task<ServiceResponse> ReadResponseAsync(HttpResponseMessage httpResponse)
        {
            var content = httpResponse == null
                ? string.Empty
                : await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

            try
            {
                if (!string.IsNullOrWhiteSpace(content))
                {
                    var parsed = JsonConvert.DeserializeObject<ServiceResponse>(content);
                    if (parsed != null)
                    {
                        return parsed;
                    }
                }
            }
            catch (JsonException)
            {
                // ignore parsing errors and fall back to synthetic response
            }

            return new ServiceResponse
            {
                IsSuccessful = httpResponse?.IsSuccessStatusCode ?? false,
                Message = !string.IsNullOrWhiteSpace(content)
                    ? content
                    : httpResponse?.ReasonPhrase ?? "No response content"
            };
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _httpClient.Dispose();
            _disposed = true;
        }
    }
}
