using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using SLib23T1080004.DataLayer.Interfaces;
using SLib23T1080004.Models.DTOs;
using SLib23T1080004.Models.Entities;
namespace SLib23T1080004.BussinesLayer;
public class EmployeeService
{
    private readonly IEmployeeRepository _employees;
    public EmployeeService(IEmployeeRepository employees) => _employees = employees;
    public async Task<EmployeeDTO?> AuthenticateAsync(string? email, string? password)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Trim().Length > 254 ||
            string.IsNullOrEmpty(password) || password.Length > 128)
            return null;
        var employee = await _employees.FindByEmailAsync(email.Trim());
        if (employee == null || !employee.IsWorking || employee.Role is not (0 or 1) ||
            !VerifyPassword(password, employee.Password))
            return null;
        // Upgrade legacy plain-text passwords only after successful verification.
        if (!employee.Password!.StartsWith("PBKDF2$", StringComparison.Ordinal) &&
            !await _employees.ChangePasswordAsync(employee.EmployeeId, HashPassword(password)))
            return null;
        return new EmployeeDTO
        {
            EmployeeId = employee.EmployeeId, FirstName = employee.FirstName,
            LastName = employee.LastName, Email = employee.Email,
            IsWorking = employee.IsWorking, Role = employee.Role
        };
    }
    private static bool VerifyPassword(string password, string? storedHash)
    {
        if (string.IsNullOrEmpty(storedHash)) return false;
        if (!storedHash.StartsWith("PBKDF2$", StringComparison.Ordinal))
        {
            var supplied = SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(password));
            var stored = SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(storedHash));
            return CryptographicOperations.FixedTimeEquals(supplied, stored);
        }
        var parts = storedHash.Split('$');
        if (parts.Length != 4 || parts[0] != "PBKDF2" ||
            !int.TryParse(parts[1], out var iterations) || iterations < 1 || iterations > 1000000)
            return false;
        try
        {
            var salt = Convert.FromBase64String(parts[2]);
            var expected = Convert.FromBase64String(parts[3]);
            if (salt.Length != 16 || expected.Length != 32) return false;
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, 32);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException) { return false; }
    }
    public async Task<PagedResult<EmployeeDTO>> SearchAsync(string? keyword = null, bool? isWorking = null, int page = 1, int pageSize = 10)
    {
        keyword = Clean(keyword);
        if (keyword?.Length > 200)
            throw new ValidationException("Từ khóa tìm kiếm tối đa 200 ký tự.");
        pageSize = Math.Clamp(pageSize, 1, 100);
        var count = await _employees.CountAsync(keyword, isWorking);
        page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(count / (double)pageSize)));
        return new PagedResult<EmployeeDTO> { Items = (await _employees.SearchAsync(keyword, isWorking, page, pageSize)).ToList(), TotalCount = count, Page = page, PageSize = pageSize };
    }
    public async Task<EmployeeDTO?> GetAsync(int id)
    {
        CheckId(id);
        return await _employees.GetAsync(id);
    }
    public async Task<int> AddAsync(Employee employee)
    {
        ValidateAndThrow(employee);
        if (employee.Password != null)
            ValidatePasswordAndThrow(employee.Password);
        if (await _employees.EmailExistsAsync(employee.Email))
            throw FieldError("Email", "Email nhân viên đã tồn tại.");
        employee.IsWorking = true;
        employee.Role = 0;
        employee.Password = employee.Password == null ? null : HashPassword(employee.Password);
        var id = await _employees.AddAsync(employee);
        if (id <= 0)
            throw new InvalidOperationException("Không thể thêm nhân viên.");
        return id;
    }
    public async Task<bool> UpdateAsync(Employee employee)
    {
        ValidateAndThrow(employee);
        var saved = await Require(employee.EmployeeId);
        if (await _employees.EmailExistsAsync(employee.Email, employee.EmployeeId))
            throw FieldError("Email", "Email nhân viên đã tồn tại.");
        employee.IsWorking = saved.IsWorking;
        employee.Role = saved.Role;
        employee.Password = null;
        if (!await _employees.UpdateAsync(employee))
            throw new InvalidOperationException("Không thể cập nhật hồ sơ nhân viên.");
        return true;
    }
    public async Task<bool> SetWorkingAsync(int id, bool working)
    {
        await Require(id);
        if (!await _employees.SetWorkingAsync(id, working))
            throw new InvalidOperationException("Không thể đổi trạng thái làm việc.");
        return true;
    }
    public async Task<bool> ChangePasswordAsync(int id, string? password, string? confirmation)
    {
        await Require(id);
        ValidatePasswordAndThrow(password);
        if (password != confirmation)
            throw FieldError("ConfirmPassword", "Mật khẩu xác nhận không khớp.");
        if (!await _employees.ChangePasswordAsync(id, HashPassword(password!)))
            throw new InvalidOperationException("Không thể đổi mật khẩu nhân viên.");
        return true;
    }
    public async Task<bool> InUseAsync(int id)
    {
        CheckId(id);
        return await _employees.InUsedAsync(id);
    }
    public async Task<bool> DeleteAsync(int id)
    {
        await Require(id);
        if (await _employees.InUsedAsync(id))
            throw new InvalidOperationException("Không thể xóa nhân viên đã lập phiếu mượn. Có thể chuyển trạng thái nghỉ việc.");
        if (!await _employees.DeleteAsync(id))
            throw new InvalidOperationException("Không thể xóa nhân viên do hồ sơ đã thay đổi hoặc có dữ liệu liên quan.");
        return true;
    }
    private async Task<EmployeeDTO> Require(int id)
    {
        CheckId(id);
        return await _employees.GetAsync(id) ?? throw new InvalidOperationException("Nhân viên không tồn tại.");
    }
    public IReadOnlyList<ValidationResult> ValidateInput(Employee? employee)
    {
        var errors = new List<ValidationResult>();
        void Error(string field, string message) => errors.Add(new ValidationResult(message, new[] { field }));
        if (employee == null)
        {
            Error("", "Thông tin nhân viên không được để trống.");
            return errors;
        }
        employee.FirstName = employee.FirstName?.Trim() ?? string.Empty;
        employee.LastName = employee.LastName?.Trim() ?? string.Empty;
        employee.Email = employee.Email?.Trim() ?? string.Empty;
        employee.Phone = Clean(employee.Phone);
        employee.Address = Clean(employee.Address);
        void Text(string? value, string field, string label, int max, bool required = false)
        {
            if (required && string.IsNullOrWhiteSpace(value))
                Error(field, $"{label} không được để trống.");
            if (value?.Length > max)
                Error(field, $"{label} tối đa {max} ký tự.");
            if (value?.Any(char.IsControl) == true)
                Error(field, $"{label} chứa ký tự không hợp lệ.");
        }
        Text(employee.FirstName, "FirstName", "Tên", 100, true);
        Text(employee.LastName, "LastName", "Họ và tên đệm", 100, true);
        Text(employee.Email, "Email", "Email", 254, true);
        Text(employee.Phone, "Phone", "Số điện thoại", 30);
        Text(employee.Address, "Address", "Địa chỉ", 500);
        if (employee.DateOfBirth > DateOnly.FromDateTime(DateTime.Today))
            Error("DateOfBirth", "Ngày sinh không được ở tương lai.");
        if (employee.Email.Length > 0 && !new EmailAddressAttribute().IsValid(employee.Email))
            Error("Email", "Email không đúng định dạng.");
        if (employee.Phone != null && (!Regex.IsMatch(employee.Phone, @"\A\+?[0-9 ().-]+\z") || employee.Phone.Count(char.IsAsciiDigit) < 7 || employee.Phone.Count(char.IsAsciiDigit) > 15))
            Error("Phone", "Số điện thoại phải có từ 7 đến 15 chữ số và đúng định dạng.");
        return errors;
    }
    private void ValidateAndThrow(Employee? employee)
    {
        var errors = ValidateInput(employee);
        if (errors.Count > 0)
            throw new ValidationException(errors[0], null, employee);
    }
    private static void ValidatePasswordAndThrow(string? password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8 || password.Length > 128)
            throw FieldError("Password", "Mật khẩu phải từ 8 đến 128 ký tự và không được chỉ chứa khoảng trắng.");
    }
    private static string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 600000, HashAlgorithmName.SHA256, 32);
        return $"PBKDF2$600000${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }
    private static ValidationException FieldError(string field, string message) => new(new ValidationResult(message, new[] { field }), null, null);
    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
    private static void CheckId(int id)
    {
        if (id <= 0)
            throw new ArgumentOutOfRangeException(nameof(id), "Mã nhân viên phải lớn hơn 0.");
    }
}
