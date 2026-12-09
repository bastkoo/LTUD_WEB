namespace SLib23T1080004.Models.DTOs;

/// <summary>DTO chứa kết quả tìm kiếm và phân trang danh sách độc giả.</summary>
public class MemberSearchResultDTO
{
    /// <summary>Danh sách độc giả của trang hiện tại.</summary>
    public IReadOnlyList<MemberDTO> Items { get; set; } = Array.Empty<MemberDTO>();
    /// <summary>Tổng số độc giả khớp điều kiện tìm kiếm.</summary>
    public int TotalCount { get; set; }
    /// <summary>Trang hiện tại.</summary>
    public int Page { get; set; } = 1;
    /// <summary>Số dòng trên mỗi trang.</summary>
    public int PageSize { get; set; } = 10;
    /// <summary>Tổng số trang.</summary>
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
}

