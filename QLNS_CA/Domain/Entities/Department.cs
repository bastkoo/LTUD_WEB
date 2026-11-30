//File Domain/Entities/Department.cs
namespace QLNS_CA.Domain.Entities
{
    public class Department
    {
        public int DeptId { get; set; }
        public string DeptName { get; set; } = string.Empty;
    }
}


//File Domain/Entities/Employee.cs
namespace QLNS_CA.Domain.Entities
{
    public class Employee
    {
        public int EmpId { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? Gender { get; set; }
        public DateTime? Birthday { get; set; }
        public string? Address { get; set; }
        public int DeptId { get; set; }

        // Không có DeptName ở đây — Domain Entity chỉ phản ánh đúng cấu trúc
        // nghiệp vụ của một nhân viên, không quan tâm dữ liệu sẽ hiển thị ra sao.
    }
}

