using System;
using System.Data;
using System.Data.SqlClient;

namespace DatabaseInfoService.Infrastructure
{
    internal sealed class ManagedSqlConnection : IDisposable
    {
        private SqlConnection _connection;
        private string _currentConnectionString;
        private DateTime _lastUsedUtc = DateTime.MinValue;

        public bool HasOpenConnection => _connection != null && _connection.State == ConnectionState.Open;

        public string DataSource => HasOpenConnection ? _connection.DataSource : string.Empty;

        public string DatabaseName => HasOpenConnection ? _connection.Database : string.Empty;

        public string ServerVersion => HasOpenConnection ? _connection.ServerVersion : null;

        public DateTime LastUsedUtc => _lastUsedUtc;

        public void Open(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("Connection string must be provided.", nameof(connectionString));
            }

            if (HasOpenConnection && string.Equals(_currentConnectionString, connectionString, StringComparison.Ordinal))
            {
                Touch();
                return;
            }

            Close();

            _connection = new SqlConnection(connectionString);
            _connection.Open();
            _currentConnectionString = connectionString;
            Touch();
        }

        public void EnsureOpen()
        {
            if (!HasOpenConnection)
            {
                throw new InvalidOperationException("SQL connection has not been opened.");
            }
        }

        public bool IsIdle(TimeSpan timeout)
        {
            if (!HasOpenConnection)
            {
                return true;
            }

            if (timeout <= TimeSpan.Zero)
            {
                return false;
            }

            return DateTime.UtcNow - _lastUsedUtc > timeout;
        }

        public void Touch()
        {
            _lastUsedUtc = DateTime.UtcNow;
        }

        public void Close()
        {
            _currentConnectionString = null;

            if (_connection == null)
            {
                return;
            }

            _connection.Dispose();
            _connection = null;
        }

        public void Dispose()
        {
            Close();
        }
    }
}
