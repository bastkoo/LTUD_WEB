namespace SLib23T1080004.Models.Entities
{
    /// <summary>Bảng trung gian thể hiện mối quan hệ nhiều-nhiều giữa Sách và Thể loại.</summary>
    public class BookCategory
    {
        /// <summary>Mã định danh sách (Khóa ngoại kết hợp).</summary>
        public int BookId { get; set; }
        /// <summary>Mã định danh thể loại (Khóa ngoại kết hợp).</summary>
        public int CategoryId { get; set; }
    }
}
