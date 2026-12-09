using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using SLib23T1080004.DataLayer.Interfaces;
using SLib23T1080004.Models.DTOs;
using SLib23T1080004.Models.Entities;

namespace SLib23T1080004.BussinesLayer;

/// <summary>Dịch vụ nghiệp vụ quản lý bản sao vật lý của sách (BookCopy).</summary>
public class BookCopyService
{
    /// <summary>Danh sách giá trị tình trạng vật lý hợp lệ.</summary>
    public static readonly string[] ValidConditions = { "New", "Good", "Fair", "Damaged" };
    /// <summary>Danh sách giá trị trạng thái lưu thông hợp lệ.</summary>
    public static readonly string[] ValidStatuses = { "Available", "OnLoan", "Reserved", "Lost", "Withdrawn" };

    private readonly IBookCopyRepository _copies;
    private readonly IBookRepository _books;
    private readonly ILocationRepository _locations;

    /// <summary>Khởi tạo BookCopyService với các repository cần thiết.</summary>
    public BookCopyService(IBookCopyRepository copies, IBookRepository books, ILocationRepository locations)
    {
        _copies = copies;
        _books = books;
        _locations = locations;
    }

    /// <summary>Lấy danh sách bản sao thuộc một đầu sách.</summary>
    public async Task<IEnumerable<BookCopyDTO>> ListByBookAsync(int bookId)
    {
        if (bookId <= 0) throw new ValidationException("Mã đầu sách không hợp lệ.");
        return await _copies.ListByBookAsync(bookId);
    }

    /// <summary>Lấy thông tin chi tiết một bản sao theo mã.</summary>
    public async Task<BookCopyDTO?> GetAsync(int id)
    {
        if (id <= 0) throw new ValidationException("Mã bản sao không hợp lệ.");
        return await _copies.GetAsync(id);
    }

    /// <summary>Lấy danh sách bản sao theo tập mã định danh.</summary>
    public async Task<IEnumerable<BookCopyDTO>> GetByIdsAsync(IEnumerable<int> ids)
    {
        return await _copies.GetByIdsAsync(ids);
    }

    /// <summary>Lấy mã vạch tự tăng tiếp theo theo tiền tố (mặc định BC + 7 chữ số).</summary>
    public async Task<string> GetNextBarcodeAsync(string prefix = "BC")
    {
        return await _copies.GetNextBarcodeAsync(prefix);
    }

    /// <summary>Đổi nhanh trạng thái lưu thông của bản sao (Có sẵn, Ngừng lưu hành, Bị mất).</summary>
    public async Task<bool> UpdateStatusAsync(int id, string status)
    {
        if (id <= 0) throw new ValidationException("Mã bản sao không hợp lệ.");
        var existing = await _copies.GetAsync(id) ?? throw new InvalidOperationException("Bản sao sách không tồn tại.");
        status = (status ?? string.Empty).Trim();
        if (status is not ("Available" or "Withdrawn" or "Lost"))
            throw new ValidationException("Chỉ cho phép chuyển nhanh giữa các trạng thái: Có sẵn, Ngừng lưu hành, Bị mất.");
        if (existing.CopyStatus is "OnLoan" or "Reserved")
            throw new InvalidOperationException("Bản sao đang cho mượn hoặc đã đặt giữ nên không thể đổi trạng thái nhanh.");
        if (!await _copies.UpdateStatusAsync(id, status))
            throw new InvalidOperationException("Không thể cập nhật trạng thái bản sao.");
        return true;
    }

    /// <summary>Thêm mới một bản sao sách.</summary>
    public async Task<int> AddAsync(BookCopy copy)
    {
        ValidateAndThrow(copy);
        if (await _books.GetAsync(copy.BookId) == null)
            throw FieldError(nameof(BookCopy.BookId), "Đầu sách không tồn tại.");
        if (copy.LocationId.HasValue && await _locations.GetAsync(copy.LocationId.Value) == null)
            throw FieldError(nameof(BookCopy.LocationId), "Vị trí lưu trữ không tồn tại.");
        if (await _copies.BarcodeExistsAsync(copy.Barcode, 0))
            throw FieldError(nameof(BookCopy.Barcode), "Mã vạch bản sao đã tồn tại.");

        var id = await _copies.AddAsync(copy);
        if (id <= 0) throw new InvalidOperationException("Không thể thêm bản sao sách.");
        return id;
    }

    /// <summary>Tạo lô bản sao dựa trên tiền tố do người dùng chỉ định và chỉ số tự tăng từ CSDL.</summary>
    public async Task<int> AddBatchWithPrefixAsync(BookCopy template, string? prefix, int quantity)
    {
        var cleanPrefix = Regex.Replace((prefix ?? string.Empty).Trim().ToUpperInvariant(), @"[^A-Z]", "");
        if (string.IsNullOrEmpty(cleanPrefix)) cleanPrefix = "BC";
        if (cleanPrefix.Length > 20) cleanPrefix = cleanPrefix[..20];

        template.Barcode = await _copies.GetNextBarcodeAsync(cleanPrefix);
        return await AddBatchAsync(template, quantity);
    }

    /// <summary>Thêm mới một hoặc nhiều bản sao theo lô với mã vạch tự tăng tuần tự.</summary>
    public async Task<int> AddBatchAsync(BookCopy template, int quantity)
    {
        if (quantity < 1 || quantity > 500)
            throw new ValidationException("Số lượng nhập theo lô phải từ 1 đến 500.");

        ValidateAndThrow(template);
        if (await _books.GetAsync(template.BookId) == null)
            throw FieldError(nameof(BookCopy.BookId), "Đầu sách không tồn tại.");
        if (template.LocationId.HasValue && await _locations.GetAsync(template.LocationId.Value) == null)
            throw FieldError(nameof(BookCopy.LocationId), "Vị trí lưu trữ không tồn tại.");

        var barcodes = GenerateSequentialBarcodes(template.Barcode, quantity);
        foreach (var bc in barcodes)
        {
            if (bc.Length > 50)
                throw FieldError(nameof(BookCopy.Barcode), $"Mã vạch '{bc}' vượt quá 50 ký tự.");
            if (await _copies.BarcodeExistsAsync(bc, 0))
                throw FieldError(nameof(BookCopy.Barcode), $"Mã vạch '{bc}' đã tồn tại trong hệ thống.");
        }

        var items = barcodes.Select(bc => new BookCopy
        {
            BookId = template.BookId,
            Barcode = bc,
            LocationId = template.LocationId,
            AcquisitionDate = template.AcquisitionDate,
            AcquisitionPrice = template.AcquisitionPrice,
            CopyCondition = template.CopyCondition,
            CopyStatus = template.CopyStatus,
            Notes = template.Notes
        }).ToList();

        return await _copies.AddBatchAsync(items);
    }

    /// <summary>Sinh danh sách mã vạch tăng dần từ mã vạch bắt đầu (mặc định tối thiểu 7 chữ số).</summary>
    public static List<string> GenerateSequentialBarcodes(string startBarcode, int quantity)
    {
        var code = (startBarcode ?? string.Empty).Trim().ToUpperInvariant();
        var match = Regex.Match(code, @"^(.*?)(\d+)$");
        if (!match.Success)
            throw new ValidationException(new ValidationResult("Mã vạch phải kết thúc bằng số (ví dụ: BC0000001) để tự tăng.", new[] { nameof(BookCopy.Barcode) }), null, null);

        var prefix = match.Groups[1].Value;
        var numStr = match.Groups[2].Value;
        var width = Math.Max(7, numStr.Length);
        if (!long.TryParse(numStr, out var startNum))
            throw new ValidationException(new ValidationResult("Phần số trong mã vạch không hợp lệ.", new[] { nameof(BookCopy.Barcode) }), null, null);

        var result = new List<string>(quantity);
        for (int i = 0; i < quantity; i++)
        {
            result.Add(prefix + (startNum + i).ToString($"D{width}"));
        }
        return result;
    }

    /// <summary>Cập nhật thông tin một bản sao sách.</summary>
    public async Task<bool> UpdateAsync(BookCopy copy)
    {
        ValidateAndThrow(copy);
        if (copy.BookCopyId <= 0) throw new ValidationException("Mã bản sao không hợp lệ.");
        var existing = await _copies.GetAsync(copy.BookCopyId) ?? throw new InvalidOperationException("Bản sao sách không tồn tại.");
        copy.BookId = existing.BookId;
        if (copy.LocationId.HasValue && await _locations.GetAsync(copy.LocationId.Value) == null)
            throw FieldError(nameof(BookCopy.LocationId), "Vị trí lưu trữ không tồn tại.");
        if (await _copies.BarcodeExistsAsync(copy.Barcode, copy.BookCopyId))
            throw FieldError(nameof(BookCopy.Barcode), "Mã vạch bản sao đã tồn tại.");

        if (!await _copies.UpdateAsync(copy))
            throw new InvalidOperationException("Không thể cập nhật bản sao sách.");
        return true;
    }

    /// <summary>Cập nhật hàng loạt các bản sao đã chọn (giữ nguyên mã vạch).</summary>
    public async Task<int> UpdateBatchAsync(IEnumerable<int> ids, int bookId, int? locationId, DateOnly? acquisitionDate, decimal? acquisitionPrice, string copyCondition, string copyStatus, string? notes)
    {
        var idList = ids.Distinct().ToArray();
        if (idList.Length == 0)
            throw new ValidationException("Vui lòng chọn ít nhất một bản sao để cập nhật.");

        if (locationId.HasValue && await _locations.GetAsync(locationId.Value) == null)
            throw FieldError(nameof(BookCopy.LocationId), "Vị trí lưu trữ không tồn tại.");

        copyCondition = string.IsNullOrWhiteSpace(copyCondition) ? "Good" : copyCondition.Trim();
        copyStatus = string.IsNullOrWhiteSpace(copyStatus) ? "Available" : copyStatus.Trim();
        notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

        if (!ValidConditions.Contains(copyCondition))
            throw FieldError(nameof(BookCopy.CopyCondition), "Tình trạng bản sao không hợp lệ.");
        if (!ValidStatuses.Contains(copyStatus))
            throw FieldError(nameof(BookCopy.CopyStatus), "Trạng thái lưu thông không hợp lệ.");
        if (acquisitionPrice.HasValue && acquisitionPrice < 0)
            throw FieldError(nameof(BookCopy.AcquisitionPrice), "Giá nhập không được âm.");
        if (notes?.Length > 1000)
            throw FieldError(nameof(BookCopy.Notes), "Ghi chú tối đa 1000 ký tự.");

        var existingCopies = (await _copies.GetByIdsAsync(idList)).ToList();
        if (existingCopies.Count != idList.Length || existingCopies.Any(c => c.BookId != bookId))
            throw new InvalidOperationException("Một số bản sao đã chọn không tồn tại hoặc không thuộc đầu sách này.");

        return await _copies.UpdateBatchAsync(idList, locationId, acquisitionDate, acquisitionPrice, copyCondition, copyStatus, notes);
    }

    /// <summary>Kiểm tra bản sao có đang được sử dụng trong giao dịch mượn/trả không.</summary>
    public async Task<bool> InUseAsync(int id)
    {
        if (id <= 0) throw new ValidationException("Mã bản sao không hợp lệ.");
        return await _copies.InUsedAsync(id);
    }

    /// <summary>Xóa bản sao sách nếu chưa phát sinh giao dịch mượn/trả.</summary>
    public async Task<bool> DeleteAsync(int id)
    {
        if (id <= 0) throw new ValidationException("Mã bản sao không hợp lệ.");
        if (await _copies.GetAsync(id) == null)
            throw new InvalidOperationException("Bản sao sách không tồn tại.");
        if (await _copies.InUsedAsync(id))
            throw new InvalidOperationException("Không thể xóa bản sao đang cho mượn, đang đặt giữ hoặc đã có lịch sử mượn/trả.");
        if (!await _copies.DeleteAsync(id))
            throw new InvalidOperationException("Không thể xóa bản sao sách.");
        return true;
    }

    /// <summary>Chuẩn hóa và kiểm tra hợp lệ dữ liệu đầu vào của bản sao sách.</summary>
    public IReadOnlyList<ValidationResult> ValidateInput(BookCopy? copy)
    {
        var errors = new List<ValidationResult>();
        void Error(string field, string message) => errors.Add(new ValidationResult(message, new[] { field }));

        if (copy == null)
        {
            Error("", "Thông tin bản sao không được để trống.");
            return errors;
        }

        copy.Barcode = copy.Barcode?.Trim().ToUpperInvariant() ?? string.Empty;
        copy.CopyCondition = string.IsNullOrWhiteSpace(copy.CopyCondition) ? "Good" : copy.CopyCondition.Trim();
        copy.CopyStatus = string.IsNullOrWhiteSpace(copy.CopyStatus) ? "Available" : copy.CopyStatus.Trim();
        copy.Notes = string.IsNullOrWhiteSpace(copy.Notes) ? null : copy.Notes.Trim();

        if (copy.BookId <= 0)
            Error(nameof(BookCopy.BookId), "Đầu sách không hợp lệ.");
        if (string.IsNullOrWhiteSpace(copy.Barcode))
            Error(nameof(BookCopy.Barcode), "Mã vạch bản sao không được để trống.");
        else if (copy.Barcode.Length > 50)
            Error(nameof(BookCopy.Barcode), "Mã vạch tối đa 50 ký tự.");
        if (copy.LocationId.HasValue && copy.LocationId <= 0)
            Error(nameof(BookCopy.LocationId), "Vị trí lưu trữ không hợp lệ.");
        if (copy.AcquisitionPrice.HasValue && copy.AcquisitionPrice < 0)
            Error(nameof(BookCopy.AcquisitionPrice), "Giá nhập không được âm.");
        if (!ValidConditions.Contains(copy.CopyCondition))
            Error(nameof(BookCopy.CopyCondition), "Tình trạng bản sao không hợp lệ.");
        if (!ValidStatuses.Contains(copy.CopyStatus))
            Error(nameof(BookCopy.CopyStatus), "Trạng thái lưu thông không hợp lệ.");
        if (copy.Notes?.Length > 1000)
            Error(nameof(BookCopy.Notes), "Ghi chú tối đa 1000 ký tự.");

        return errors;
    }

    private void ValidateAndThrow(BookCopy copy)
    {
        var errors = ValidateInput(copy);
        if (errors.Count > 0)
            throw new ValidationException(errors[0], null, null);
    }

    private static ValidationException FieldError(string field, string message) =>
        new(new ValidationResult(message, new[] { field }), null, null);
}
