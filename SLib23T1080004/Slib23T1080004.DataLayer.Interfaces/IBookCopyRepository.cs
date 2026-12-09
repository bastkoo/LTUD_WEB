using SLib23T1080004.Models.DTOs;
using SLib23T1080004.Models.Entities;

namespace SLib23T1080004.DataLayer.Interfaces;

/// <summary>Giao di?n truy xu?t d? li?u b?n sao v?t lý c?a sách (BookCopy).</summary>
public interface IBookCopyRepository
{
    /// <summary>L?y danh sách b?n sao thu?c m?t d?u sách.</summary>
    Task<IEnumerable<BookCopyDTO>> ListByBookAsync(int bookId);
    /// <summary>L?y thông tin chi ti?t m?t b?n sao theo mã.</summary>
    Task<BookCopyDTO?> GetAsync(int id);
    /// <summary>L?y danh sách b?n sao theo t?p mã d?nh danh.</summary>
    Task<IEnumerable<BookCopyDTO>> GetByIdsAsync(IEnumerable<int> ids);
    /// <summary>Ki?m tra mã v?ch dã t?n t?i hay chua (lo?i tr? b?n ghi hi?n t?i n?u có).</summary>
    Task<bool> BarcodeExistsAsync(string barcode, int excludedId = 0);
    /// <summary>Sinh mã v?ch ti?p theo theo ti?n t? (m?c d?nh BC + 7 ch? s?).</summary>
    Task<string> GetNextBarcodeAsync(string prefix = "BC");
    /// <summary>Thêm m?i m?t b?n sao sách.</summary>
    Task<int> AddAsync(BookCopy copy);
    /// <summary>Thêm m?i hàng lo?t b?n sao sách trong m?t transaction.</summary>
    Task<int> AddBatchAsync(IEnumerable<BookCopy> copies);
    /// <summary>C?p nh?t thông tin m?t b?n sao sách.</summary>
    Task<bool> UpdateAsync(BookCopy copy);
    /// <summary>C?p nh?t hàng lo?t các b?n sao dã ch?n (gi? nguyên mã v?ch).</summary>
    Task<int> UpdateBatchAsync(IEnumerable<int> ids, int? locationId, DateOnly? acquisitionDate, decimal? acquisitionPrice, string copyCondition, string copyStatus, string? notes);
    /// <summary>C?p nh?t nhanh tr?ng thái luu thông c?a m?t b?n sao.</summary>
    Task<bool> UpdateStatusAsync(int id, string copyStatus);
    /// <summary>Xóa vinh vi?n m?t b?n sao sách.</summary>
    Task<bool> DeleteAsync(int id);
    /// <summary>Ki?m tra b?n sao có dang du?c mu?n, d?t gi? ho?c có l?ch s? giao d?ch không.</summary>
    Task<bool> InUsedAsync(int id);
}
