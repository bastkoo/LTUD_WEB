namespace SLib23T1080004.Models.Entities
{
    /// <summary>Biểu diễn thực thể Loại thành viên (MemberType) quy định hạn mức mượn sách.</summary>
    public class MemberType
    {
        /// <summary>Mã định danh loại thành viên (Khóa chính).</summary>
        public int MemberTypeId { get; set; }
        /// <summary>Tên loại thành viên (Ví dụ: Sinh viên, Giảng viên, VIP...).</summary>
        public string TypeName { get; set; } = string.Empty;
        /// <summary>Số lượng sách tối đa được phép mượn cùng lúc.</summary>
        public int MaxActiveLoans { get; set; } = 3;
        /// <summary>Số ngày cho phép mượn trong một đợt.</summary>
        public int LoanPeriodDays { get; set; } = 14;
        /// <summary>Số lần tối đa được phép gia hạn sách.</summary>
        public int MaxRenewals { get; set; } = 0;
        /// <summary>Trạng thái hoạt động của loại thành viên.</summary>
        public bool IsActive { get; set; }
    }
}
