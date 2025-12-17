namespace DatabaseInfoService.Models
{
    public class SqlVersionResponse : OperationResult
    {
        public string Version { get; private set; }

        public static SqlVersionResponse Succeeded(string version, string message = "SQL Server version retrieved.")
        {
            return new SqlVersionResponse
            {
                IsSuccessful = true,
                Version = version,
                Message = message
            };
        }

        public static SqlVersionResponse Failed(string message)
        {
            return new SqlVersionResponse
            {
                IsSuccessful = false,
                Message = message
            };
        }
    }
}
