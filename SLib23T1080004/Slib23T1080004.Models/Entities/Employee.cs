using System;

namespace SLib23T1080004.Models.Entities
{
    /// <summary>Biểu diễn thực thể Nhân viên (Employee) làm việc tại thư viện.</summary>
    public class Employee
    {
        /// <summary>Mã định danh của nhân viên (Khóa chính).</summary>
        public int EmployeeId { get; set; }
        /// <summary>Tên đệm và tên của nhân viên.</summary>
        public string FirstName { get; set; } = string.Empty;
        /// <summary>Họ của nhân viên.</summary>
        public string LastName { get; set; } = string.Empty;
        /// <summary>Ngày sinh của nhân viên.</summary>
        public DateOnly? DateOfBirth { get; set; }
        /// <summary>Địa chỉ email công việc/cá nhân của nhân viên.</summary>
        public string Email { get; set; } = string.Empty;
        /// <summary>Số điện thoại liên lạc của nhân viên.</summary>
        public string? Phone { get; set; }
        /// <summary>Địa chỉ nơi ở của nhân viên.</summary>
        public string? Address { get; set; }
        /// <summary>Mật khẩu đăng nhập hệ thống của nhân viên.</summary>
        public string? Password { get; set; }
        /// <summary>Trạng thái làm việc (True: Đang làm việc, False: Đã nghỉ việc).</summary>
        public bool IsWorking { get; set; }
        /// <summary>0: Nhân viên; 1: Quản lý.</summary>
        public int Role { get; set; }
    }
}
