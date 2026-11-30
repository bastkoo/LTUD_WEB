using Dapper;
using Microsoft.Data.SqlClient;
using SLib23T1080004.DataLayer.Interfaces;
using SLib23T1080004.Models.DTOs;
using SLib23T1080004.Models.Entities;

namespace SLib23T1080004.DataLayer.SQLServer;

public class MemberRepository : IMemberRepository
{
    private readonly DbHelper _dbHelper;
    private const string StatusSql = "CASE WHEN m.MemberStatus = 'Active' AND m.ExpiredAt < CAST(GETDATE() AS date) THEN 'Expired' ELSE m.MemberStatus END";
    private const string FromSql = " FROM dbo.Members m LEFT JOIN dbo.MemberTypes t ON t.MemberTypeId = m.MemberTypeId ";
    private const string SelectSql = @"SELECT m.MemberId, m.MemberCode, m.MemberTypeId, m.FullName,
        m.DateOfBirth, m.Gender, m.Email, m.Phone, m.Address, m.Organization,
        m.RegisteredAt, m.ExpiredAt, " + StatusSql + @" AS MemberStatus, m.Notes,
        COALESCE(t.TypeName, N'Chưa phân loại') AS TypeName";
    private const string FilterSql = @" WHERE (@Name IS NULL OR m.FullName LIKE @Name ESCAPE '~')
        AND (@MemberTypeId IS NULL OR m.MemberTypeId = @MemberTypeId)
        AND (@Status IS NULL OR " + StatusSql + " = @Status) ";

    static MemberRepository() => SqlMapper.AddTypeHandler(new DateOnlyTypeHandler());
    public MemberRepository(DbHelper dbHelper) => _dbHelper = dbHelper;

    private static string? NamePattern(string? name) => string.IsNullOrWhiteSpace(name) ? null :
        "%" + name.Trim().Replace("~", "~~").Replace("%", "~%").Replace("_", "~_").Replace("[", "~[") + "%";

    public async Task<int> CountAsync(string? name, int? memberTypeId, string? status)
    {
        using var db = _dbHelper.GetConnection();
        return await db.ExecuteScalarAsync<int>("SELECT COUNT(1)" + FromSql + FilterSql,
            new { Name = NamePattern(name), MemberTypeId = memberTypeId, Status = status });
    }

    public async Task<IEnumerable<MemberDTO>> SearchAsync(string? name, int? memberTypeId, string? status, int page, int pageSize)
    {
        using var db = _dbHelper.GetConnection();
        return await db.QueryAsync<MemberDTO>(SelectSql + FromSql + FilterSql +
            " ORDER BY m.MemberId DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY",
            new { Name = NamePattern(name), MemberTypeId = memberTypeId, Status = status, Offset = ((long)page - 1) * pageSize, PageSize = pageSize });
    }

    public async Task<MemberDTO?> GetAsync(int id)
    {
        using var db = _dbHelper.GetConnection();
        return await db.QueryFirstOrDefaultAsync<MemberDTO>(SelectSql + FromSql + " WHERE m.MemberId = @Id", new { Id = id });
    }

    public async Task<bool> MemberCodeExistsAsync(string code, int excludedId = 0)
    {
        using var db = _dbHelper.GetConnection();
        return await db.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM dbo.Members WHERE MemberCode = @Code AND MemberId <> @ExcludedId",
            new { Code = code, ExcludedId = excludedId }) > 0;
    }

    public async Task<int> AddAsync(Member member)
    {
        using var db = _dbHelper.GetConnection();
        try
        {
            return await db.ExecuteScalarAsync<int>(@"INSERT INTO dbo.Members
                (MemberCode, MemberTypeId, FullName, DateOfBirth, Gender, Email, Phone, Address,
                 Organization, RegisteredAt, ExpiredAt, MemberStatus, Notes)
                VALUES (@MemberCode, @MemberTypeId, @FullName, @DateOfBirth, @Gender, @Email, @Phone,
                 @Address, @Organization, @RegisteredAt, @ExpiredAt, @MemberStatus, @Notes);
                SELECT CAST(SCOPE_IDENTITY() AS int);", member);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            throw new InvalidOperationException("Mã thẻ độc giả đã tồn tại.", ex);
        }
    }

    public async Task<bool> UpdateAsync(Member member)
    {
        using var db = _dbHelper.GetConnection();
        try
        {
            // Không cập nhật trạng thái, ngày đăng ký và hạn thẻ từ form sửa hồ sơ.
            return await db.ExecuteAsync(@"UPDATE dbo.Members SET MemberCode = @MemberCode,
                MemberTypeId = @MemberTypeId, FullName = @FullName, DateOfBirth = @DateOfBirth,
                Gender = @Gender, Email = @Email, Phone = @Phone, Address = @Address,
                Organization = @Organization, Notes = @Notes WHERE MemberId = @MemberId", member) > 0;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            throw new InvalidOperationException("Mã thẻ độc giả đã tồn tại.", ex);
        }
    }

    public async Task<bool> SetLockedAsync(int id, bool locked)
    {
        using var db = _dbHelper.GetConnection();
        return await db.ExecuteAsync(@"UPDATE dbo.Members SET MemberStatus = CASE
            WHEN @Locked = 1 THEN 'Suspended'
            WHEN ExpiredAt < CAST(GETDATE() AS date) THEN 'Expired' ELSE 'Active' END
            WHERE MemberId = @Id", new { Id = id, Locked = locked }) > 0;
    }

    public async Task<bool> RenewCardAsync(int id, DateOnly today)
    {
        using var db = _dbHelper.GetConnection();
        // Tính hạn mới ngay trong SQL, giữ nguyên trạng thái khóa/đóng.
        return await db.ExecuteAsync(@"UPDATE dbo.Members SET
            ExpiredAt = DATEADD(year, 1, CASE WHEN ExpiredAt > @Today THEN ExpiredAt ELSE @Today END),
            MemberStatus = CASE WHEN MemberStatus = 'Expired' THEN 'Active' ELSE MemberStatus END
            WHERE MemberId = @Id", new { Id = id, Today = today }) > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var db = _dbHelper.GetConnection();
        return await db.ExecuteAsync(@"DELETE FROM dbo.Members WHERE MemberId = @Id
            AND NOT EXISTS (SELECT 1 FROM dbo.Loans WHERE MemberId = @Id)", new { Id = id }) > 0;
    }

    public async Task<bool> InUsedAsync(int id)
    {
        using var db = _dbHelper.GetConnection();
        return await db.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM dbo.Loans WHERE MemberId = @Id", new { Id = id }) > 0;
    }
}
