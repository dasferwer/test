namespace DatabaseInfoClient.Models
{
    public class ServiceResponse
    {
        public bool IsSuccessful { get; set; }

        public string Message { get; set; }

        public string DataSource { get; set; }

        public string DatabaseName { get; set; }

        public string Version { get; set; }
    }
}
