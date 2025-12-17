using System;
using System.ComponentModel;
using System.Configuration;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using DatabaseInfoClient.Commands;
using DatabaseInfoClient.Models;
using DatabaseInfoClient.Services;

namespace DatabaseInfoClient.ViewModels
{
    public sealed class MainViewModel : INotifyPropertyChanged, IDisposable
    {
        private readonly DatabaseInfoServiceClient _serviceClient;
        private string _baseAddress;
        private string _connectionString;
        private string _outputLog;
        private string _statusMessage;
        private bool _isBusy;
        private bool _isDisposed;

        public MainViewModel()
        {
            _serviceClient = new DatabaseInfoServiceClient();
            BaseAddress = ConfigurationManager.AppSettings["ServiceBaseAddress"] ?? "http://localhost:5005";
            ConnectionString = "Server=localhost;Database=master;Trusted_Connection=True;";
            OutputLog = string.Empty;
            StatusMessage = "Ready";

            OpenConnectionCommand = new AsyncRelayCommand(OpenConnectionAsync, CanExecuteAction);
            GetVersionCommand = new AsyncRelayCommand(GetVersionAsync, CanExecuteAction);
            CloseConnectionCommand = new AsyncRelayCommand(CloseConnectionAsync, CanExecuteAction);
            ClearLogCommand = new AsyncRelayCommand(ClearLogAsync, () => !IsBusy);

            AppendLog($"Client ready. Using service URL {BaseAddress}.");
            AppendLog("Configure the connection string and press Open Connection.");
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public ICommand OpenConnectionCommand { get; }

        public ICommand GetVersionCommand { get; }

        public ICommand CloseConnectionCommand { get; }

        public ICommand ClearLogCommand { get; }

        public string BaseAddress
        {
            get => _baseAddress;
            set => SetField(ref _baseAddress, value);
        }

        public string ConnectionString
        {
            get => _connectionString;
            set => SetField(ref _connectionString, value);
        }

        public string OutputLog
        {
            get => _outputLog;
            private set => SetField(ref _outputLog, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            private set => SetField(ref _statusMessage, value);
        }

        public bool IsBusy
        {
            get => _isBusy;
            private set
            {
                if (SetField(ref _isBusy, value))
                {
                    RaiseCommandCanExecuteChanged();
                }
            }
        }

        private bool CanExecuteAction()
        {
            return !IsBusy;
        }

        private async Task OpenConnectionAsync()
        {
            await ExecuteServiceCall(
                "Open connection",
                () => _serviceClient.OpenConnectionAsync(BaseAddress, ConnectionString));
        }

        private async Task GetVersionAsync()
        {
            await ExecuteServiceCall(
                "Get SQL version",
                () => _serviceClient.GetSqlVersionAsync(BaseAddress));
        }

        private async Task CloseConnectionAsync()
        {
            await ExecuteServiceCall(
                "Close connection",
                () => _serviceClient.CloseConnectionAsync(BaseAddress));
        }

        private Task ClearLogAsync()
        {
            OutputLog = string.Empty;
            AppendLog("Log cleared.");
            return Task.CompletedTask;
        }

        private async Task ExecuteServiceCall(string actionName, Func<Task<ServiceResponse>> action)
        {
            if (action == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(BaseAddress))
            {
                AppendLog("Service URL is required.");
                return;
            }

            try
            {
                IsBusy = true;
                StatusMessage = actionName + " in progress...";
                var response = await action();
                AppendLog(BuildMessage(actionName, response));
            }
            catch (Exception ex)
            {
                AppendLog($"{actionName} failed: {ex.Message}");
            }
            finally
            {
                StatusMessage = "Ready";
                IsBusy = false;
            }
        }

        private static string BuildMessage(string actionName, ServiceResponse response)
        {
            if (response == null)
            {
                return actionName + " failed: Empty response received.";
            }

            var builder = new StringBuilder();
            builder.Append(actionName);
            builder.Append(response.IsSuccessful ? " succeeded" : " failed");
            if (!string.IsNullOrWhiteSpace(response.Message))
            {
                builder.Append(": ");
                builder.Append(response.Message);
            }

            if (!string.IsNullOrWhiteSpace(response.DataSource) || !string.IsNullOrWhiteSpace(response.DatabaseName))
            {
                builder.Append(" (Data source: ");
                builder.Append(string.IsNullOrWhiteSpace(response.DataSource) ? "n/a" : response.DataSource);
                builder.Append(" / Database: ");
                builder.Append(string.IsNullOrWhiteSpace(response.DatabaseName) ? "n/a" : response.DatabaseName);
                builder.Append(")");
            }

            if (!string.IsNullOrWhiteSpace(response.Version))
            {
                builder.Append(" (SQL version: ");
                builder.Append(response.Version);
                builder.Append(")");
            }

            return builder.ToString();
        }

        private void AppendLog(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            var entry = $"[{DateTime.Now:HH:mm:ss}] {message}";
            OutputLog = string.IsNullOrEmpty(OutputLog)
                ? entry
                : OutputLog + Environment.NewLine + entry;
        }

        private bool SetField<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (Equals(field, value))
            {
                return false;
            }

            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private void RaiseCommandCanExecuteChanged()
        {
            (OpenConnectionCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            (GetVersionCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            (CloseConnectionCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            (ClearLogCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _serviceClient.Dispose();
            _isDisposed = true;
        }
    }
}
