namespace SLib23T1080004.Models.DTOs;

/// <summary>DTO chứa các tiêu chí tìm kiếm và thông số phân trang cho danh sách đầu sách.</summary>
public class BookSearchFilterDTO
{
    /// <summary>Từ khóa tìm kiếm (tên sách, phụ đề, tác giả, ISBN).</summary>
    public string? Keyword { get; set; }
    /// <summary>Mã nhà xuất bản cần lọc.</summary>
    public int? PublisherId { get; set; }
    /// <summary>Mã ngôn ngữ cần lọc.</summary>
    public int? LanguageId { get; set; }
    /// <summary>Mã tác giả cần lọc.</summary>
    public int? AuthorId { get; set; }
    /// <summary>Mã thể loại cần lọc.</summary>
    public int? CategoryId { get; set; }
    /// <summary>Trạng thái hoạt động cần lọc (null = tất cả).</summary>
    public bool? IsActive { get; set; }
    /// <summary>Trang hiện tại.</summary>
    public int Page { get; set; } = 1;
    /// <summary>Số dòng trên mỗi trang.</summary>
    public int PageSize { get; set; } = 10;
}

