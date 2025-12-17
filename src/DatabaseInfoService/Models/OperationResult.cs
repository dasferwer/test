namespace DatabaseInfoService.Models
{
    /// <summary>
    /// Base DTO describing service execution result.
    /// </summary>
    public class OperationResult
    {
        public bool IsSuccessful { get; protected set; }

        public string Message { get; protected set; }

        public static OperationResult Success(string message = "Operation completed successfully.")
        {
            return new OperationResult
            {
                IsSuccessful = true,
                Message = message
            };
        }

        public static OperationResult Fail(string message)
        {
            return new OperationResult
            {
                IsSuccessful = false,
                Message = message
            };
        }
    }
}
