using SLib23T1080004.Models.Entities;
namespace SLib23T1080004.Models.DTOs;
public class EmployeeDTO : Employee
{
    public string FullName => (LastName + " " + FirstName).Trim();
    public string WorkStatusName => IsWorking ? "Đang làm việc" : "Đã nghỉ việc";
    // Các truy vấn DTO không lấy mật khẩu từ database.
}
