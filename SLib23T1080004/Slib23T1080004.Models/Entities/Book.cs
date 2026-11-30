using System;

namespace SLib23T1080004.Models.Entities
{
    /// <summary>Biểu diễn thực thể Sách (Book) lưu thông tin chung của đầu sách.</summary>
    public class Book
    {
        /// <summary>Mã định danh cuốn sách (Khóa chính).</summary>
        public int BookId { get; set; }
        /// <summary>Mã chuẩn quốc tế cho sách (ISBN).</summary>
        public string? ISBN { get; set; }
        /// <summary>Tiêu đề chính của sách.</summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>Tiêu đề phụ của sách (nếu có).</summary>
        public string? Subtitle { get; set; }
        /// <summary>Mã nhà xuất bản (Khóa ngoại tham chiếu bảng Publishers).</summary>
        public int? PublisherId { get; set; }
        /// <summary>Mã ngôn ngữ (Khóa ngoại tham chiếu bảng Languages).</summary>
        public int? LanguageId { get; set; }
        /// <summary>Năm xuất bản sách.</summary>
        public short? PublicationYear { get; set; }
        /// <summary>Phiên bản xuất bản (Edition).</summary>
        public string? Edition { get; set; }
        /// <summary>Tóm tắt nội dung/mô tả về sách.</summary>
        public string? Description { get; set; }
        /// <summary>Tổng số trang sách.</summary>
        public int? PageCount { get; set; }
        /// <summary>Đường dẫn lưu trữ hình ảnh bìa sách.</summary>
        public string? CoverImagePath { get; set; }
        /// <summary>Trạng thái hoạt động của đầu sách.</summary>
        public bool IsActive { get; set; }
        /// <summary>Thời điểm tạo bản ghi sách.</summary>
        public DateTime CreatedAt { get; set; }
        /// <summary>Thời điểm cập nhật thông tin sách gần nhất.</summary>
        public DateTime? UpdatedAt { get; set; }
    }
}
