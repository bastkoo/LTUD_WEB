namespace SLib23T1080004.Models.Entities
{
    /// <summary>Biểu diễn thực thể Bản sao vật lý của sách (BookCopy) dùng để cho mượn.</summary>
    public class BookCopy
    {
        /// <summary>Mã định danh bản sao sách (Khóa chính).</summary>
        public int BookCopyId { get; set; }
        /// <summary>Mã đầu sách tương ứng (Khóa ngoại tham chiếu bảng Books).</summary>
        public int BookId { get; set; }
        /// <summary>Mã vạch định danh duy nhất cho từng bản sao vật lý.</summary>
        public string Barcode { get; set; } = string.Empty;
        /// <summary>Mã vị trí lưu trữ trong thư viện (Khóa ngoại tham chiếu bảng Locations).</summary>
        public int? LocationId { get; set; }
        /// <summary>Ngày bổ sung/nhập kho bản sao sách.</summary>
        public DateOnly? AcquisitionDate { get; set; }
        /// <summary>Giá mua/giá nhập của bản sao sách.</summary>
        public decimal? AcquisitionPrice { get; set; }
        /// <summary>Tình trạng vật lý của bản sao (Ví dụ: New, Good, Fair, Damaged).</summary>
        public string CopyCondition { get; set; } = "Good";
        /// <summary>Trạng thái lưu thông của bản sao (Ví dụ: Available, OnLoan, Reserved, Lost, Withdrawn).</summary>
        public string CopyStatus { get; set; } = "Available";
        /// <summary>Ghi chú thêm về bản sao sách.</summary>
        public string? Notes { get; set; }
    }
}
