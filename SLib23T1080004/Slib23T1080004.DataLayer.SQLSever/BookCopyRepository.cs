using System.Text.RegularExpressions;
using Dapper;
using Microsoft.Data.SqlClient;
using SLib23T1080004.DataLayer.Interfaces;
using SLib23T1080004.Models.DTOs;
using SLib23T1080004.Models.Entities;

namespace SLib23T1080004.DataLayer.SQLServer;

/// <summary>Cài đặt truy xuất dữ liệu SQL Server cho bảng BookCopies.</summary>
public class BookCopyRepository : IBookCopyRepository
{
    private readonly DbHelper _dbHelper;
    /// <summary>Khởi tạo repository với DbHelper.</summary>
    public BookCopyRepository(DbHelper dbHelper) => _dbHelper = dbHelper;

    private const string SelectSql = @"SELECT c.*, b.Title AS BookTitle,
        l.LocationCode, l.LocationName, l.Floor AS LocationFloor, l.Room AS LocationRoom, l.Shelf AS LocationShelf
        FROM dbo.BookCopies c
        JOIN dbo.Books b ON b.BookId = c.BookId
        LEFT JOIN dbo.Locations l ON l.LocationId = c.LocationId ";

    /// <summary>Lấy danh sách bản sao thuộc một đầu sách.</summary>
    public async Task<IEnumerable<BookCopyDTO>> ListByBookAsync(int bookId)
    {
        using var db = _dbHelper.GetConnection();
        return await db.QueryAsync<BookCopyDTO>(SelectSql + "WHERE c.BookId = @BookId ORDER BY c.BookCopyId DESC", new { BookId = bookId });
    }

    /// <summary>Lấy thông tin chi tiết một bản sao theo mã.</summary>
    public async Task<BookCopyDTO?> GetAsync(int id)
    {
        using var db = _dbHelper.GetConnection();
        return await db.QuerySingleOrDefaultAsync<BookCopyDTO>(SelectSql + "WHERE c.BookCopyId = @Id", new { Id = id });
    }

    /// <summary>Lấy danh sách bản sao theo tập mã định danh.</summary>
    public async Task<IEnumerable<BookCopyDTO>> GetByIdsAsync(IEnumerable<int> ids)
    {
        var idList = ids.Distinct().ToArray();
        if (idList.Length == 0) return Array.Empty<BookCopyDTO>();
        using var db = _dbHelper.GetConnection();
        return await db.QueryAsync<BookCopyDTO>(SelectSql + "WHERE c.BookCopyId IN @Ids ORDER BY c.BookCopyId", new { Ids = idList });
    }

    /// <summary>Kiểm tra mã vạch đã tồn tại hay chưa.</summary>
    public async Task<bool> BarcodeExistsAsync(string barcode, int excludedId = 0)
    {
        using var db = _dbHelper.GetConnection();
        return await db.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM dbo.BookCopies WHERE Barcode = @Barcode AND BookCopyId <> @ExcludedId",
            new { Barcode = barcode, ExcludedId = excludedId }) > 0;
    }

    /// <summary>Tìm chỉ số lớn nhất theo tiền tố (7 chữ số) và sinh mã vạch tiếp theo.</summary>
    public async Task<string> GetNextBarcodeAsync(string prefix = "BC")
    {
        var cleanPrefix = NormalizePrefix(prefix);
        var escaped = cleanPrefix.Replace("~", "~~").Replace("%", "~%").Replace("_", "~_").Replace("[", "~[");
        using var db = _dbHelper.GetConnection();
        var barcodes = await db.QueryAsync<string>(
            "SELECT Barcode FROM dbo.BookCopies WHERE Barcode LIKE @Pattern ESCAPE '~'",
            new { Pattern = escaped + "[0-9][0-9][0-9][0-9][0-9][0-9][0-9]" });
        long max = 0;
        var regex = new Regex("^" + Regex.Escape(cleanPrefix) + @"(\d{7})$", RegexOptions.IgnoreCase);
        foreach (var b in barcodes)
        {
            var m = regex.Match(b);
            if (m.Success && long.TryParse(m.Groups[1].Value, out var num) && num > max)
                max = num;
        }
        return $"{cleanPrefix}{max + 1:D7}";
    }

    private static string NormalizePrefix(string? prefix)
    {
        var p = (prefix ?? string.Empty).Trim().ToUpperInvariant();
        p = Regex.Replace(p, @"[^A-Z]", "");
        if (string.IsNullOrEmpty(p)) return "BC";
        return p.Length > 20 ? p[..20] : p;
    }

    /// <summary>Thêm mới một bản sao sách.</summary>
    public async Task<int> AddAsync(BookCopy copy)
    {
        using var db = _dbHelper.GetConnection();
        try
        {
            return await db.ExecuteScalarAsync<int>(@"INSERT dbo.BookCopies
                (BookId, Barcode, LocationId, AcquisitionDate, AcquisitionPrice, CopyCondition, CopyStatus, Notes)
                VALUES (@BookId, @Barcode, @LocationId, @AcquisitionDate, @AcquisitionPrice, @CopyCondition, @CopyStatus, @Notes);
                SELECT CAST(SCOPE_IDENTITY() AS int);", copy);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627 or 547)
        {
            throw new InvalidOperationException("Không thể thêm bản sao: Mã vạch đã tồn tại hoặc dữ liệu liên quan không hợp lệ.", ex);
        }
    }

    /// <summary>Thêm mới hàng loạt bản sao sách trong một transaction.</summary>
    public async Task<int> AddBatchAsync(IEnumerable<BookCopy> copies)
    {
        var list = copies.ToList();
        if (list.Count == 0) return 0;

        using var db = _dbHelper.GetConnection();
        await db.OpenAsync();
        using var tx = db.BeginTransaction();
        try
        {
            const string sql = @"INSERT dbo.BookCopies
                (BookId, Barcode, LocationId, AcquisitionDate, AcquisitionPrice, CopyCondition, CopyStatus, Notes)
                VALUES (@BookId, @Barcode, @LocationId, @AcquisitionDate, @AcquisitionPrice, @CopyCondition, @CopyStatus, @Notes);";
            var affected = await db.ExecuteAsync(sql, list, tx);
            tx.Commit();
            return affected;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627 or 547)
        {
            throw new InvalidOperationException("Không thể thêm lô bản sao: Một hoặc nhiều mã vạch đã tồn tại hoặc dữ liệu liên quan không hợp lệ.", ex);
        }
    }

    /// <summary>Cập nhật thông tin một bản sao sách.</summary>
    public async Task<bool> UpdateAsync(BookCopy copy)
    {
        using var db = _dbHelper.GetConnection();
        try
        {
            return await db.ExecuteAsync(@"UPDATE dbo.BookCopies SET
                LocationId = @LocationId, Barcode = @Barcode, AcquisitionDate = @AcquisitionDate,
                AcquisitionPrice = @AcquisitionPrice, CopyCondition = @CopyCondition,
                CopyStatus = @CopyStatus, Notes = @Notes
                WHERE BookCopyId = @BookCopyId", copy) > 0;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627 or 547)
        {
            throw new InvalidOperationException("Không thể cập nhật bản sao: Mã vạch đã tồn tại hoặc dữ liệu liên quan không hợp lệ.", ex);
        }
    }

    /// <summary>Cập nhật nhanh trạng thái lưu thông của một bản sao.</summary>
    public async Task<bool> UpdateStatusAsync(int id, string copyStatus)
    {
        using var db = _dbHelper.GetConnection();
        return await db.ExecuteAsync(
            "UPDATE dbo.BookCopies SET CopyStatus = @CopyStatus WHERE BookCopyId = @Id",
            new { Id = id, CopyStatus = copyStatus }) > 0;
    }

    /// <summary>Cập nhật hàng loạt các bản sao đã chọn (giữ nguyên mã vạch).</summary>
    public async Task<int> UpdateBatchAsync(IEnumerable<int> ids, int? locationId, DateOnly? acquisitionDate, decimal? acquisitionPrice, string copyCondition, string copyStatus, string? notes)
    {
        var idList = ids.Distinct().ToArray();
        if (idList.Length == 0) return 0;

        using var db = _dbHelper.GetConnection();
        try
        {
            return await db.ExecuteAsync(@"UPDATE dbo.BookCopies SET
                LocationId = @LocationId,
                AcquisitionDate = @AcquisitionDate,
                AcquisitionPrice = @AcquisitionPrice,
                CopyCondition = @CopyCondition,
                CopyStatus = @CopyStatus,
                Notes = @Notes
                WHERE BookCopyId IN @Ids",
                new
                {
                    Ids = idList,
                    LocationId = locationId,
                    AcquisitionDate = acquisitionDate,
                    AcquisitionPrice = acquisitionPrice,
                    CopyCondition = copyCondition,
                    CopyStatus = copyStatus,
                    Notes = notes
                });
        }
        catch (SqlException ex) when (ex.Number is 547)
        {
            throw new InvalidOperationException("Không thể cập nhật hàng loạt: Dữ liệu vị trí hoặc trạng thái không hợp lệ.", ex);
        }
    }

    /// <summary>Kiểm tra bản sao có đang được mượn, đặt giữ hoặc có lịch sử mượn/trả hay không.</summary>
    public async Task<bool> InUsedAsync(int id)
    {
        using var db = _dbHelper.GetConnection();
        return await db.ExecuteScalarAsync<int>(@"SELECT CASE WHEN
            EXISTS(SELECT 1 FROM dbo.LoanDetails WHERE BookCopyId = @Id)
            OR EXISTS(SELECT 1 FROM dbo.BookCopies WHERE BookCopyId = @Id AND CopyStatus IN ('OnLoan','Reserved'))
            THEN 1 ELSE 0 END", new { Id = id }) > 0;
    }

    /// <summary>Xóa vĩnh viễn một bản sao sách.</summary>
    public async Task<bool> DeleteAsync(int id)
    {
        using var db = _dbHelper.GetConnection();
        try
        {
            return await db.ExecuteAsync("DELETE dbo.BookCopies WHERE BookCopyId = @Id", new { Id = id }) > 0;
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            throw new InvalidOperationException("Không thể xóa bản sao đang có dữ liệu mượn/trả liên quan.", ex);
        }
    }
}
