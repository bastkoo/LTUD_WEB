namespace SLib23T1080004.Models.Entities
{
    /// <summary>Biểu diễn thực thể Vị trí lưu trữ vật lý (Location) trong thư viện (Tầng, phòng, kệ sách...).</summary>
    public class Location
    {
        /// <summary>Mã định danh vị trí (Khóa chính).</summary>
        public int LocationId { get; set; }
        /// <summary>Mã mã hóa vị trí duy nhất.</summary>
        public string LocationCode { get; set; } = string.Empty;
        /// <summary>Tên mô tả vị trí.</summary>
        public string LocationName { get; set; } = string.Empty;
        /// <summary>Tầng đặt sách.</summary>
        public string? Floor { get; set; }
        /// <summary>Phòng đặt sách.</summary>
        public string? Room { get; set; }
        /// <summary>Kệ sách.</summary>
        public string? Shelf { get; set; }
        /// <summary>Mô tả bổ sung về vị trí.</summary>
        public string? Description { get; set; }
        /// <summary>Trạng thái kích hoạt vị trí.</summary>
        public bool IsActive { get; set; }
    }
}
