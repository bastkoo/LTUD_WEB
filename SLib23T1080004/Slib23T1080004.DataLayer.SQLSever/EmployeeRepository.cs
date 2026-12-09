using Dapper;
using Microsoft.Data.SqlClient;
using SLib23T1080004.DataLayer.Interfaces;
using SLib23T1080004.Models.DTOs;
using SLib23T1080004.Models.Entities;
namespace SLib23T1080004.DataLayer.SQLServer;
public class EmployeeRepository : IEmployeeRepository
{
    private readonly DbHelper _dbHelper;
    static EmployeeRepository() => SqlMapper.AddTypeHandler(new DateOnlyTypeHandler());
    public EmployeeRepository(DbHelper dbHelper) => _dbHelper = dbHelper;
    // Không đưa cột Password vào các DTO đọc/hiển thị.
    private const string SelectSql = "SELECT EmployeeId,FirstName,LastName,DateOfBirth,Email,Phone,Address,IsWorking,Role FROM dbo.Employees ";
    private const string FilterSql = @" WHERE (@Keyword IS NULL OR (LastName+' '+FirstName) LIKE @Keyword ESCAPE '~' OR Email LIKE @Keyword ESCAPE '~')
        AND (@IsWorking IS NULL OR IsWorking=@IsWorking) ";
    private static string? Pattern(string? keyword) => string.IsNullOrWhiteSpace(keyword) ? null : "%" + keyword.Replace("~", "~~").Replace("%", "~%").Replace("_", "~_").Replace("[", "~[") + "%";
    public async Task<Employee?> FindByEmailAsync(string email)
    {
        using var db = _dbHelper.GetConnection();
        return await db.QuerySingleOrDefaultAsync<Employee>(
            "SELECT EmployeeId,FirstName,LastName,Email,Password,IsWorking,Role FROM dbo.Employees WHERE Email=@Email AND Role IN (0,1)", new { Email = email });
    }
    public async Task<int> CountAsync(string? keyword, bool? isWorking)
    {
        using var db = _dbHelper.GetConnection();
        return await db.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM dbo.Employees" + FilterSql, new
        {
            Keyword = Pattern(keyword),
            IsWorking = isWorking
        });
    }
    public async Task<IEnumerable<EmployeeDTO>> SearchAsync(string? keyword, bool? isWorking, int page, int pageSize)
    {
        using var db = _dbHelper.GetConnection();
        return await db.QueryAsync<EmployeeDTO>(SelectSql + FilterSql + " ORDER BY EmployeeId DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY", new
        {
            Keyword = Pattern(keyword),
            IsWorking = isWorking,
            Offset = ((long)page - 1) * pageSize,
            PageSize = pageSize
        });
    }
    public async Task<EmployeeDTO?> GetAsync(int id)
    {
        using var db = _dbHelper.GetConnection();
        return await db.QueryFirstOrDefaultAsync<EmployeeDTO>(SelectSql + " WHERE EmployeeId=@Id", new
        {
            Id = id
        });
    }
    public async Task<bool> EmailExistsAsync(string email, int excludedId = 0)
    {
        using var db = _dbHelper.GetConnection();
        return await db.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM dbo.Employees WHERE Email=@Email AND EmployeeId<>@ExcludedId", new
        {
            Email = email,
            ExcludedId = excludedId
        }) > 0;
    }
    public async Task<int> AddAsync(Employee employee)
    {
        using var db = _dbHelper.GetConnection();
        try
        {
            return await db.ExecuteScalarAsync<int>(@"INSERT dbo.Employees(FirstName,LastName,DateOfBirth,Email,Phone,Address,Password,IsWorking,Role)
            VALUES(@FirstName,@LastName,@DateOfBirth,@Email,@Phone,@Address,@Password,@IsWorking,@Role); SELECT CAST(SCOPE_IDENTITY() AS int);", employee);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627) { throw new InvalidOperationException("Email nhân viên đã tồn tại.", ex); }
    }
    public async Task<bool> UpdateAsync(Employee employee)
    {
        using var db = _dbHelper.GetConnection();
        try
        {
            return await db.ExecuteAsync(@"UPDATE dbo.Employees SET FirstName=@FirstName,LastName=@LastName,DateOfBirth=@DateOfBirth,
            Email=@Email,Phone=@Phone,Address=@Address WHERE EmployeeId=@EmployeeId", employee) > 0;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627) { throw new InvalidOperationException("Email nhân viên đã tồn tại.", ex); }
    }
    public async Task<bool> SetWorkingAsync(int id, bool working)
    {
        using var db = _dbHelper.GetConnection();
        return await db.ExecuteAsync("UPDATE dbo.Employees SET IsWorking=@Working WHERE EmployeeId=@Id", new
        {
            Id = id,
            Working = working
        }) > 0;
    }
    public async Task<bool> ChangePasswordAsync(int id, string passwordHash)
    {
        using var db = _dbHelper.GetConnection();
        return await db.ExecuteAsync("UPDATE dbo.Employees SET Password=@Password WHERE EmployeeId=@Id", new
        {
            Id = id,
            Password = passwordHash
        }) > 0;
    }
    public async Task<bool> InUsedAsync(int id)
    {
        using var db = _dbHelper.GetConnection();
        return await db.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM dbo.Loans WHERE EmployeeId=@Id", new
        {
            Id = id
        }) > 0;
    }
    public async Task<bool> DeleteAsync(int id)
    {
        using var db = _dbHelper.GetConnection();
        try
        {
            return await db.ExecuteAsync(@"DELETE dbo.Employees WHERE EmployeeId=@Id AND NOT EXISTS(SELECT 1 FROM dbo.Loans WHERE EmployeeId=@Id)", new
            {
                Id = id
            }) > 0;
        }
        catch (SqlException ex) when (ex.Number == 547) { throw new InvalidOperationException("Không thể xóa nhân viên vì đã có dữ liệu nghiệp vụ liên quan.", ex); }
    }
}
