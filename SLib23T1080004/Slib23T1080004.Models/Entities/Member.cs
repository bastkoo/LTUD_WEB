using System;

namespace SLib23T1080004.Models.Entities
{
    /// <summary>Biểu diễn thực thể Thành viên thư viện (Member).</summary>
    public class Member
    {
        /// <summary>Mã định danh thành viên (Khóa chính).</summary>
        public int MemberId { get; set; }
        /// <summary>Mã thẻ thành viên duy nhất.</summary>
        public string MemberCode { get; set; } = string.Empty;
        /// <summary>Mã loại thành viên (Khóa ngoại tham chiếu bảng MemberTypes).</summary>
        public int MemberTypeId { get; set; }
        /// <summary>Họ và tên đầy đủ của thành viên.</summary>
        public string FullName { get; set; } = string.Empty;
        /// <summary>Ngày sinh của thành viên.</summary>
        public DateOnly? DateOfBirth { get; set; }
        /// <summary>Giới tính của thành viên (Male, Female, Other).</summary>
        public string? Gender { get; set; }
        /// <summary>Địa chỉ email của thành viên.</summary>
        public string? Email { get; set; }
        /// <summary>Số điện thoại liên hệ của thành viên.</summary>
        public string? Phone { get; set; }
        /// <summary>Địa chỉ liên lạc của thành viên.</summary>
        public string? Address { get; set; }
        /// <summary>Đơn vị công tác/Lớp học của thành viên.</summary>
        public string? Organization { get; set; }
        /// <summary>Thời điểm đăng ký tài khoản thẻ thư viện.</summary>
        public DateTime RegisteredAt { get; set; }
        /// <summary>Ngày hết hạn thẻ thư viện.</summary>
        public DateOnly? ExpiredAt { get; set; }
        /// <summary>Trạng thái thẻ thành viên (Active, Suspended, Expired, Closed).</summary>
        public string MemberStatus { get; set; } = "Active";
        /// <summary>Ghi chú thêm về thành viên.</summary>
        public string? Notes { get; set; }
    }
}
