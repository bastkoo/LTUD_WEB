using System;

namespace SLib23T1080004.Models.Entities
{
    /// <summary>Biểu diễn thực thể Nhà xuất bản (Publisher) trong hệ thống thư viện.</summary>
    public class Publisher
    {
        /// <summary>Mã định danh của nhà xuất bản (Khóa chính).</summary>
        public int PublisherId { get; set; }
        /// <summary>Tên nhà xuất bản.</summary>
        public string PublisherName { get; set; } = string.Empty;
        /// <summary>Địa chỉ của nhà xuất bản.</summary>
        public string? Address { get; set; }
        /// <summary>Số điện thoại liên hệ của nhà xuất bản.</summary>
        public string? Phone { get; set; }
        /// <summary>Địa chỉ email của nhà xuất bản.</summary>
        public string? Email { get; set; }
        /// <summary>Website của nhà xuất bản.</summary>
        public string? Website { get; set; }
        /// <summary>Trạng thái hoạt động (True: Đang hoạt động, False: Ngừng hoạt động).</summary>
        public bool IsActive { get; set; }
        /// <summary>Thời điểm tạo bản ghi.</summary>
        public DateTime CreatedAt { get; set; }
    }
}
