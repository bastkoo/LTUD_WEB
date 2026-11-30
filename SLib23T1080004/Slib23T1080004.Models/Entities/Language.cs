namespace SLib23T1080004.Models.Entities
{
    /// <summary>Biểu diễn thực thể Ngôn ngữ sách (Language) trong hệ thống.</summary>
    public class Language
    {
        /// <summary>Mã định danh ngôn ngữ (Khóa chính).</summary>
        public int LanguageId { get; set; }
        /// <summary>Mã viết tắt ngôn ngữ (Ví dụ: VI, EN).</summary>
        public string LanguageCode { get; set; } = string.Empty;
        /// <summary>Tên đầy đủ của ngôn ngữ.</summary>
        public string LanguageName { get; set; } = string.Empty;
        /// <summary>Trạng thái sử dụng của ngôn ngữ.</summary>
        public bool IsActive { get; set; }
    }
}
