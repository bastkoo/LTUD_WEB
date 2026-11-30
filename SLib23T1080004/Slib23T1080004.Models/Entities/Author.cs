using System;

namespace SLib23T1080004.Models.Entities
{
    /// <summary>Biểu diễn thực thể Tác giả (Author) trong hệ thống thư viện.</summary>
    public class Author
    {
        /// <summary>Mã định danh của tác giả (Khóa chính).</summary>
        public int AuthorId { get; set; }
        /// <summary>Tên đầy đủ của tác giả.</summary>
        public string AuthorName { get; set; } = string.Empty;
        /// <summary>Tiểu sử tóm tắt về tác giả.</summary>
        public string? Biography { get; set; }
        /// <summary>Ngày sinh của tác giả.</summary>
        public DateOnly? BirthDate { get; set; }
        /// <summary>Ngày mất của tác giả (nếu có).</summary>
        public DateOnly? DeathDate { get; set; }
        /// <summary>Trạng thái hoạt động của tác giả trong hệ thống.</summary>
        public bool IsActive { get; set; }
    }
}
