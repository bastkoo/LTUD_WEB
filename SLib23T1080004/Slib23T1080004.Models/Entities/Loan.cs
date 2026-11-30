using System;

namespace SLib23T1080004.Models.Entities
{
    /// <summary>Biểu diễn thực thể Phiếu mượn sách (Loan).</summary>
    public class Loan
    {
        /// <summary>Mã định danh phiếu mượn (Khóa chính).</summary>
        public int LoanId { get; set; }
        /// <summary>Mã phiếu mượn hiển thị (Loan Code).</summary>
        public string LoanCode { get; set; } = string.Empty;
        /// <summary>Mã thành viên mượn sách (Khóa ngoại tham chiếu bảng Members).</summary>
        public int MemberId { get; set; }
        /// <summary>Mã nhân viên xử lý phiếu mượn (Khóa ngoại tham chiếu bảng Employees).</summary>
        public int? EmployeeId { get; set; }
        /// <summary>Thời điểm lập phiếu mượn.</summary>
        public DateTime BorrowedAt { get; set; }
        /// <summary>Trạng thái của phiếu mượn (Active, Completed, Cancelled).</summary>
        public string LoanStatus { get; set; } = "Active";
        /// <summary>Ghi chú về phiếu mượn.</summary>
        public string? Notes { get; set; }
    }
}
