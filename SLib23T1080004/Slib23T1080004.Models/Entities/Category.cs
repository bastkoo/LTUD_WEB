namespace SLib23T1080004.Models.Entities
{
    /// <summary>Biểu diễn thực thể Thể loại sách (Category) hỗ trợ phân cấp cha - con.</summary>
    public class Category
    {
        /// <summary>Mã định danh thể loại (Khóa chính).</summary>
        public int CategoryId { get; set; }
        /// <summary>Tên thể loại sách.</summary>
        public string CategoryName { get; set; } = string.Empty;
        /// <summary>Mã định danh thể loại cha (Hỗ trợ cấu trúc cây phân cấp).</summary>
        public int? ParentCategoryId { get; set; }
        /// <summary>Mô tả chi tiết về thể loại.</summary>
        public string? Description { get; set; }
        /// <summary>Trạng thái hoạt động của thể loại.</summary>
        public bool IsActive { get; set; }
    }
}
