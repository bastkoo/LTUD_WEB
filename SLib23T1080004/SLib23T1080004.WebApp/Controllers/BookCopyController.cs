using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SLib23T1080004.BussinesLayer;
using SLib23T1080004.Models.Entities;

namespace SLib23T1080004.WebApp.Controllers;

/// <summary>Controller quản lý các bản sao vật lý (BookCopy) thuộc từng đầu sách.</summary>
[Authorize(Roles = WebUserRoles.Employee)]
public class BookCopyController : Controller
{
    private readonly BookCopyService _copies;
    private readonly BookService _books;
    private readonly LocationService _locations;

    /// <summary>Khởi tạo BookCopyController.</summary>
    public BookCopyController(BookCopyService copies, BookService books, LocationService locations)
    {
        _copies = copies;
        _books = books;
        _locations = locations;
    }

    /// <summary>Hiển thị danh sách bản sao thuộc một đầu sách, hỗ trợ lọc theo mã vạch, tình trạng và trạng thái.</summary>
    public async Task<IActionResult> Index(int bookId, string? keyword = null, string? copyCondition = null, string? copyStatus = null)
    {
        if (bookId <= 0) return NotFound();
        var book = await _books.GetAsync(bookId);
        if (book == null) return NotFound();

        var kw = keyword?.Trim();
        var cond = copyCondition?.Trim();
        var st = copyStatus?.Trim();

        var list = (await _copies.ListByBookAsync(bookId)).ToList();
        ViewBag.TotalCopyCount = list.Count;

        if (!string.IsNullOrEmpty(kw))
        {
            list = list.Where(c =>
                c.Barcode.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                c.LocationFullDisplay.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrEmpty(c.Notes) && c.Notes.Contains(kw, StringComparison.OrdinalIgnoreCase)))
                .ToList();
        }
        if (!string.IsNullOrEmpty(cond))
            list = list.Where(c => string.Equals(c.CopyCondition, cond, StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrEmpty(st))
            list = list.Where(c => string.Equals(c.CopyStatus, st, StringComparison.OrdinalIgnoreCase)).ToList();

        ViewBag.Book = book;
        ViewBag.Keyword = kw;
        ViewBag.CopyCondition = cond;
        ViewBag.CopyStatus = st;
        return View(list);
    }

    /// <summary>API trả về mã vạch tiếp theo theo tiền tố (mặc định BC + 7 chữ số).</summary>
    [HttpGet]
    public async Task<IActionResult> NextBarcode(string? prefix = "BC")
    {
        var next = await _copies.GetNextBarcodeAsync(prefix ?? "BC");
        return Json(new { success = true, nextBarcode = next });
    }

    /// <summary>Hiển thị trang in hàng loạt mã vạch (Barcode) cho toàn bộ hoặc các bản sao đã chọn của một đầu sách.</summary>
    [HttpGet]
    public async Task<IActionResult> PrintBarcodes(int bookId, [FromQuery] int[]? ids = null)
    {
        if (bookId <= 0) return NotFound();
        var book = await _books.GetAsync(bookId);
        if (book == null) return NotFound();

        var list = (await _copies.ListByBookAsync(bookId)).ToList();
        if (ids != null && ids.Length > 0)
        {
            var idSet = new HashSet<int>(ids);
            list = list.Where(c => idSet.Contains(c.BookCopyId)).ToList();
        }
        list = list.OrderBy(c => c.Barcode).ToList();

        ViewBag.Book = book;
        return View(list);
    }

    /// <summary>Hiển thị form thêm mới bản sao (đơn lẻ hoặc theo lô).</summary>
    public async Task<IActionResult> Create(int bookId)
    {
        if (bookId <= 0) return NotFound();
        var book = await _books.GetAsync(bookId);
        if (book == null) return NotFound();

        var nextBarcode = await _copies.GetNextBarcodeAsync();
        await PrepareForm(book);
        ViewBag.Quantity = 1;
        return View(new BookCopy
        {
            BookId = bookId,
            Barcode = nextBarcode,
            AcquisitionDate = DateOnly.FromDateTime(DateTime.Today),
            CopyCondition = "Good",
            CopyStatus = "Available"
        });
    }

    /// <summary>Xử lý thêm mới một hoặc nhiều bản sao với phần số mã vạch do server tự sinh.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("BookId,LocationId,AcquisitionDate,AcquisitionPrice,CopyCondition,CopyStatus,Notes")] BookCopy copy, string? barcodePrefix = "BC", int quantity = 1)
    {
        if (copy.BookId <= 0) return BadRequest();
        var book = await _books.GetAsync(copy.BookId);
        if (book == null) return NotFound();

        if (quantity < 1 || quantity > 500)
            ModelState.AddModelError("Quantity", "Số lượng bản sao phải từ 1 đến 500.");

        copy.Barcode = await _copies.GetNextBarcodeAsync(barcodePrefix ?? "BC");
        ModelState.Remove(nameof(BookCopy.Barcode));
        ValidateInput(copy);
        if (ModelState.IsValid)
        {
            try
            {
                var created = await _copies.AddBatchAsync(copy, quantity);
                TempData["SuccessMessage"] = created == 1
                    ? $"Thêm bản sao '{copy.Barcode}' thành công!"
                    : $"Đã thêm lô {created} bản sao sách (bắt đầu từ {copy.Barcode}) thành công!";
                return RedirectToAction(nameof(Index), new { bookId = copy.BookId });
            }
            catch (Exception ex) { AddError(ex); }
        }
        await PrepareForm(book, copy.LocationId);
        ViewBag.Quantity = quantity;
        return View(copy);
    }

    /// <summary>Hiển thị form chỉnh sửa một bản sao.</summary>
    public async Task<IActionResult> Edit(int id)
    {
        if (id <= 0) return NotFound();
        var copy = await _copies.GetAsync(id);
        if (copy == null) return NotFound();
        var book = await _books.GetAsync(copy.BookId);
        if (book == null) return NotFound();

        await PrepareForm(book, copy.LocationId, copy.CopyStatus);
        return View(copy);
    }

    /// <summary>Xử lý cập nhật thông tin một bản sao.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("BookCopyId,BookId,Barcode,LocationId,AcquisitionDate,AcquisitionPrice,CopyCondition,CopyStatus,Notes")] BookCopy copy)
    {
        if (id <= 0 || id != copy.BookCopyId) return BadRequest();
        var existing = await _copies.GetAsync(id);
        if (existing == null) return NotFound();
        copy.BookId = existing.BookId;
        var book = await _books.GetAsync(existing.BookId);
        if (book == null) return NotFound();

        ValidateInput(copy);
        if (ModelState.IsValid)
        {
            try
            {
                await _copies.UpdateAsync(copy);
                TempData["SuccessMessage"] = "Cập nhật bản sao sách thành công!";
                return RedirectToAction(nameof(Index), new { bookId = copy.BookId });
            }
            catch (Exception ex) { AddError(ex); }
        }
        await PrepareForm(book, copy.LocationId, copy.CopyStatus);
        return View(copy);
    }

    /// <summary>Hiển thị form cập nhật hàng loạt cho các bản sao đã chọn.</summary>
    [HttpGet]
    public async Task<IActionResult> BatchEdit(int bookId, [FromQuery] int[] ids)
    {
        if (bookId <= 0) return NotFound();
        var book = await _books.GetAsync(bookId);
        if (book == null) return NotFound();

        var selected = (await _copies.GetByIdsAsync(ids ?? Array.Empty<int>()))
            .Where(c => c.BookId == bookId)
            .ToList();
        if (selected.Count == 0)
        {
            TempData["ErrorMessage"] = "Vui lòng tick chọn ít nhất một bản sao để sửa.";
            return RedirectToAction(nameof(Index), new { bookId });
        }

        var first = selected[0];
        await PrepareForm(book, first.LocationId, first.CopyStatus);
        ViewBag.SelectedCopies = selected;
        return View(new BookCopy
        {
            BookId = bookId,
            LocationId = first.LocationId,
            AcquisitionDate = first.AcquisitionDate,
            AcquisitionPrice = first.AcquisitionPrice,
            CopyCondition = first.CopyCondition,
            CopyStatus = first.CopyStatus,
            Notes = first.Notes
        });
    }

    /// <summary>Xử lý cập nhật hàng loạt các bản sao đã chọn (giữ nguyên mã vạch).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> BatchEdit(int bookId, int[] ids, int? locationId, DateOnly? acquisitionDate, decimal? acquisitionPrice, string copyCondition, string copyStatus, string? notes)
    {
        if (bookId <= 0) return NotFound();
        var book = await _books.GetAsync(bookId);
        if (book == null) return NotFound();

        var safeIds = ids ?? Array.Empty<int>();
        var selected = (await _copies.GetByIdsAsync(safeIds))
            .Where(c => c.BookId == bookId)
            .ToList();
        if (selected.Count == 0)
        {
            TempData["ErrorMessage"] = "Không tìm thấy bản sao hợp lệ để cập nhật.";
            return RedirectToAction(nameof(Index), new { bookId });
        }

        try
        {
            var updated = await _copies.UpdateBatchAsync(safeIds, bookId, locationId, acquisitionDate, acquisitionPrice, copyCondition, copyStatus, notes);
            TempData["SuccessMessage"] = $"Đã cập nhật hàng loạt {updated} bản sao (giữ nguyên mã vạch)!";
            return RedirectToAction(nameof(Index), new { bookId });
        }
        catch (Exception ex) { AddError(ex); }

        await PrepareForm(book, locationId, copyStatus);
        ViewBag.SelectedCopies = selected;
        return View(new BookCopy
        {
            BookId = bookId,
            LocationId = locationId,
            AcquisitionDate = acquisitionDate,
            AcquisitionPrice = acquisitionPrice,
            CopyCondition = copyCondition,
            CopyStatus = copyStatus,
            Notes = notes
        });
    }

    /// <summary>Đổi nhanh trạng thái lưu thông của một bản sao từ giao diện danh sách.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, string status, string? returnUrl = null)
    {
        if (id <= 0) return BadRequest();
        var copy = await _copies.GetAsync(id);
        if (copy == null) return NotFound();
        try
        {
            await _copies.UpdateStatusAsync(id, status);
            TempData["SuccessMessage"] = $"Đã chuyển trạng thái bản sao {copy.Barcode} sang \"{BookCopyLabels.StatusText(status)}\".";
        }
        catch (Exception ex) { TempData["ErrorMessage"] = Friendly(ex); }

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);
        return RedirectToAction(nameof(Index), new { bookId = copy.BookId });
    }

    /// <summary>Hiển thị trang xác nhận xóa bản sao.</summary>
    public async Task<IActionResult> Delete(int id)
    {
        if (id <= 0) return NotFound();
        var copy = await _copies.GetAsync(id);
        if (copy == null) return NotFound();
        ViewBag.InUse = await _copies.InUseAsync(id);
        return View(copy);
    }

    /// <summary>Xác nhận xóa vĩnh viễn bản sao sách.</summary>
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (id <= 0 || !ModelState.IsValid) return BadRequest();
        var copy = await _copies.GetAsync(id);
        if (copy == null) return NotFound();
        try
        {
            await _copies.DeleteAsync(id);
            TempData["SuccessMessage"] = "Xóa bản sao sách thành công!";
        }
        catch (Exception ex) { TempData["ErrorMessage"] = Friendly(ex); }
        return RedirectToAction(nameof(Index), new { bookId = copy.BookId });
    }

    private void ValidateInput(BookCopy copy)
    {
        foreach (var error in _copies.ValidateInput(copy))
            foreach (var field in error.MemberNames)
                ModelState.AddModelError(field, error.ErrorMessage ?? "Dữ liệu không hợp lệ.");
    }

    private void AddError(Exception ex)
    {
        if (ex is ValidationException v && v.ValidationResult.MemberNames.Any())
            foreach (var field in v.ValidationResult.MemberNames)
                ModelState.AddModelError(field, v.Message);
        else
            ModelState.AddModelError("", Friendly(ex));
    }

    private static string Friendly(Exception ex) =>
        ex is InvalidOperationException or ValidationException ? ex.Message : "Không thể thực hiện thao tác. Vui lòng thử lại.";

    private async Task PrepareForm(SLib23T1080004.Models.DTOs.BookDTO book, int? selectedLocationId = null, string? currentStatus = null)
    {
        ViewBag.Book = book;
        var locations = (await _locations.ListAsync())
            .Select(l => new { l.LocationId, Display = BookCopyLabels.FormatLocation(l) })
            .ToList();
        ViewBag.Locations = new SelectList(locations, "LocationId", "Display", selectedLocationId);

        ViewBag.Conditions = new SelectList(new[]
        {
            new { Value = "New", Text = "Mới" },
            new { Value = "Good", Text = "Tốt" },
            new { Value = "Fair", Text = "Trung bình" },
            new { Value = "Damaged", Text = "Hư hỏng" }
        }, "Value", "Text");

        var statuses = new List<object>
        {
            new { Value = "Available", Text = "Có sẵn" },
            new { Value = "Withdrawn", Text = "Ngừng lưu hành" },
            new { Value = "Lost", Text = "Bị mất" }
        };
        if (currentStatus == "OnLoan")
            statuses.Add(new { Value = "OnLoan", Text = "Đang cho mượn" });
        if (currentStatus == "Reserved")
            statuses.Add(new { Value = "Reserved", Text = "Đã đặt giữ" });

        ViewBag.Statuses = new SelectList(statuses, "Value", "Text", currentStatus ?? "Available");
    }
}
