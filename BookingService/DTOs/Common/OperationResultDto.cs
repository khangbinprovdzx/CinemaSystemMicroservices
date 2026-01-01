namespace BookingService.DTOs.Common
{
    /// <summary>
    /// DTO kết quả operation (cho internal use)
    /// </summary>
    public class OperationResultDto
    {
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }
        public string? ErrorCode { get; set; }

        public static OperationResultDto SuccessResult()
        {
            return new OperationResultDto { Success = true };
        }

        public static OperationResultDto FailureResult(string errorMessage, string? errorCode = null)
        {
            return new OperationResultDto
            {
                Success = false,
                ErrorMessage = errorMessage,
                ErrorCode = errorCode
            };
        }
    }

    /// <summary>
    /// Generic operation result with data
    /// </summary>
    public class OperationResultDto<T> : OperationResultDto
    {
        public T? Data { get; set; }

        public static OperationResultDto<T> SuccessResult(T data)
        {
            return new OperationResultDto<T>
            {
                Success = true,
                Data = data
            };
        }

        public new static OperationResultDto<T> FailureResult(string errorMessage, string? errorCode = null)
        {
            return new OperationResultDto<T>
            {
                Success = false,
                ErrorMessage = errorMessage,
                ErrorCode = errorCode
            };
        }
    }
}