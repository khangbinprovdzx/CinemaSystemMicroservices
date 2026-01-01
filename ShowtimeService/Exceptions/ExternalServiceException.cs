using System;

namespace ShowtimeService.Exceptions
{
    /// <summary>
    /// Exception khi gọi External Service thất bại
    /// </summary>
    public class ExternalServiceException : Exception
    {
        public string ServiceName { get; set; }
        public int? StatusCode { get; set; }

        public ExternalServiceException(string serviceName, string message) 
            : base(message)
        {
            ServiceName = serviceName;
        }

        public ExternalServiceException(string serviceName, string message, Exception innerException) 
            : base(message, innerException)
        {
            ServiceName = serviceName;
        }

        public ExternalServiceException(string serviceName, int statusCode, string message) 
            : base(message)
        {
            ServiceName = serviceName;
            StatusCode = statusCode;
        }
    }
}