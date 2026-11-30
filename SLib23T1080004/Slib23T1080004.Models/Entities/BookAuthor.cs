namespace SLib23T1080004.Models.Entities
{
    /// <summary>Bảng trung gian thể hiện mối quan hệ nhiều-nhiều giữa Sách và Tác giả.</summary>
    public class BookAuthor
    {
        /// <summary>Mã định danh sách (Khóa ngoại kết hợp).</summary>
        public int BookId { get; set; }
        /// <summary>Mã định danh tác giả (Khóa ngoại kết hợp).</summary>
        public int AuthorId { get; set; }
        /// <summary>Thứ tự sắp xếp tên tác giả khi hiển thị trên sách.</summary>
        public short AuthorOrder { get; set; }
        /// <summary>Vai trò đóng góp của tác giả đối với cuốn sách (Ví dụ: Tác giả chính, Đồng tác giả, Dịch giả...).</summary>
        public string? Contribution { get; set; }
    }
}
