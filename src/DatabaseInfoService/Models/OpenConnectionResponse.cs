namespace DatabaseInfoService.Models
{
    public class OpenConnectionResponse : OperationResult
    {
        public string DataSource { get; private set; }

        public string DatabaseName { get; private set; }

        public static OpenConnectionResponse Succeeded(string message, string dataSource, string databaseName)
        {
            return new OpenConnectionResponse
            {
                IsSuccessful = true,
                Message = message,
                DataSource = dataSource,
                DatabaseName = databaseName
            };
        }

        public static OpenConnectionResponse Failed(string message)
        {
            return new OpenConnectionResponse
            {
                IsSuccessful = false,
                Message = message
            };
        }
    }
}
