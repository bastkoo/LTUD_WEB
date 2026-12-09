using SLib23T1080004.Models.DTOs;
using SLib23T1080004.Models.Entities;
namespace SLib23T1080004.DataLayer.Interfaces;
public interface IEmployeeRepository
{
    Task<Employee?> FindByEmailAsync(string email);
    Task<int> CountAsync(string? keyword, bool? isWorking);
    Task<IEnumerable<EmployeeDTO>> SearchAsync(string? keyword, bool? isWorking, int page, int pageSize);
    Task<EmployeeDTO?> GetAsync(int id);
    Task<bool> EmailExistsAsync(string email, int excludedId = 0);
    Task<int> AddAsync(Employee employee);
    Task<bool> UpdateAsync(Employee employee);
    Task<bool> SetWorkingAsync(int id, bool working);
    Task<bool> ChangePasswordAsync(int id, string passwordHash);
    Task<bool> DeleteAsync(int id);
    Task<bool> InUsedAsync(int id);
}
