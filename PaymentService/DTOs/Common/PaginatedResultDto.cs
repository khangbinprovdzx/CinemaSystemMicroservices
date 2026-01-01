using System;
using System.Collections.Generic;

namespace PaymentService.DTOs.Common
{
    /// <summary>
    /// DTO kết quả phân trang tổng quát (Generic Paginated Result)
    /// </summary>
    public class PaginatedResultDto<T>
    {
        // ====== DATA ======
        public List<T> Data { get; set; } = new();

        // ====== PAGINATION INFO ======
        public int TotalCount { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }

        // ====== DERIVED PROPERTIES ======
        public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
        public bool HasPreviousPage => PageNumber > 1;
        public bool HasNextPage => PageNumber < TotalPages;

        // ====== CONSTRUCTORS ======
        public PaginatedResultDto() { }

        public PaginatedResultDto(List<T> data, int totalCount, int pageNumber, int pageSize)
        {
            Data = data;
            TotalCount = totalCount;
            PageNumber = pageNumber;
            PageSize = pageSize;
        }
    }
}
