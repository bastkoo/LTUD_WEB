using System;

namespace SLib23T1080004.Models.Entities
{
    /// <summary>Biểu diễn thực thể Chi tiết phiếu mượn (LoanItem) ứng với từng cuốn sách cụ thể.</summary>
    public class LoanItem
    {
        /// <summary>Mã định danh chi tiết phiếu mượn (Khóa chính).</summary>
        public int LoanItemId { get; set; }
        /// <summary>Mã phiếu mượn chứa chi tiết này (Khóa ngoại tham chiếu bảng Loans).</summary>
        public int LoanId { get; set; }
        /// <summary>Mã bản sao vật lý của sách được mượn (Khóa ngoại tham chiếu bảng BookCopies).</summary>
        public int BookCopyId { get; set; }
        /// <summary>Thời hạn phải trả sách.</summary>
        public DateTime DueAt { get; set; }
        /// <summary>Thời điểm thực tế sách được trả lại.</summary>
        public DateTime? ReturnedAt { get; set; }
        /// <summary>Trạng thái của mục mượn (Borrowed, Returned, Lost).</summary>
        public string ItemStatus { get; set; } = "Borrowed";
        /// <summary>Tình trạng sách khi trả lại (New, Good, Fair, Damaged).</summary>
        public string? ReturnCondition { get; set; }
        /// <summary>Ghi chú cho mục mượn sách.</summary>
        public string? Notes { get; set; }
    }
}
