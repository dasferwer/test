using System;
using System.Data.SqlClient;
using DatabaseInfoService.Models;

namespace DatabaseInfoService.Infrastructure
{
    public sealed class ConnectionManager : IDisposable
    {
        private readonly ManagedSqlConnection _managedConnection = new ManagedSqlConnection();
        private readonly TimeSpan _idleTimeout;

        public ConnectionManager(TimeSpan idleTimeout)
        {
            _idleTimeout = idleTimeout;
        }

        public OpenConnectionResponse OpenConnection(string connectionString)
        {
            try
            {
                _managedConnection.Open(connectionString);

                return OpenConnectionResponse.Succeeded(
                    message: $"Connected to {_managedConnection.DataSource}/{_managedConnection.DatabaseName}.",
                    dataSource: _managedConnection.DataSource,
                    databaseName: _managedConnection.DatabaseName);
            }
            catch (ArgumentException ex)
            {
                return OpenConnectionResponse.Failed(ex.Message);
            }
            catch (SqlException ex)
            {
                return OpenConnectionResponse.Failed($"SQL error: {ex.Message}");
            }
            catch (Exception ex)
            {
                return OpenConnectionResponse.Failed($"Unexpected error: {ex.Message}");
            }
        }

        public SqlVersionResponse GetSqlServerVersion()
        {
            if (!_managedConnection.HasOpenConnection)
            {
                return SqlVersionResponse.Failed("Connection is not open. Call the open endpoint first.");
            }

            if (_managedConnection.IsIdle(_idleTimeout))
            {
                _managedConnection.Close();
                return SqlVersionResponse.Failed("Connection was closed because it was idle for too long. Open a new connection and try again.");
            }

            try
            {
                _managedConnection.Touch();
                return SqlVersionResponse.Succeeded(_managedConnection.ServerVersion);
            }
            catch (SqlException ex)
            {
                return SqlVersionResponse.Failed($"SQL error: {ex.Message}");
            }
            catch (InvalidOperationException ex)
            {
                return SqlVersionResponse.Failed(ex.Message);
            }
            catch (Exception ex)
            {
                return SqlVersionResponse.Failed($"Unexpected error: {ex.Message}");
            }
        }

        public OperationResult CloseConnection()
        {
            if (!_managedConnection.HasOpenConnection)
            {
                return OperationResult.Fail("There is no active SQL connection to close.");
            }

            _managedConnection.Close();
            return OperationResult.Success("SQL connection closed.");
        }

        public void Dispose()
        {
            _managedConnection.Dispose();
        }
    }
}
