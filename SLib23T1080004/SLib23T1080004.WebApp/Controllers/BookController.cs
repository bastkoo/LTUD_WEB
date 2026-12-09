using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SLib23T1080004.BussinesLayer;
using SLib23T1080004.Models.DTOs;
using SLib23T1080004.WebApp.Models;
using System.ComponentModel.DataAnnotations;
namespace SLib23T1080004.WebApp.Controllers;
[Authorize(Roles = WebUserRoles.Employee)]

public class BookController : Controller
{
    private readonly BookService _books;
    private readonly PublisherService _publishers;
    private readonly LanguageService _languages;
    private readonly AuthorService _authors;
    private readonly CategoryService _categories;
    private const string Fields = "ISBN,Title,Subtitle,PublisherId,LanguageId,PublicationYear,Edition,Description,PageCount,CoverImagePath,AuthorIds,CategoryIds";
    public BookController(BookService books, PublisherService publishers, LanguageService languages, AuthorService authors, CategoryService categories)
    {
        _books = books;
        _publishers = publishers;
        _languages = languages;
        _authors = authors;
        _categories = categories;
    }
    public async Task<IActionResult> Index([FromQuery] BookSearchFilterDTO filter)
    {
        var model = new BookIndexViewModel { Filter = filter };
        try
        {
            model.Publishers = await _publishers.ListAsync();
            model.Languages = await _languages.ListAsync();
            model.Authors = await _authors.ListAsync();
            model.Categories = await _categories.ListAsync();
            if (ModelState.IsValid)
                model.Result = await _books.SearchAsync(filter);
        }
        catch (ValidationException ex) { ModelState.AddModelError("", ex.Message); }
        catch (Exception) { ModelState.AddModelError("", "Không thể tải danh sách sách. Vui lòng thử lại."); }
        return View(model);
    }
    public async Task<IActionResult> Details(int id)
    {
        if (id <= 0)
            return NotFound();
        var book = await _books.GetAsync(id);
        if (book == null)
            return NotFound();
        var copyService = HttpContext.RequestServices.GetService<BookCopyService>();
        ViewBag.Copies = copyService != null
            ? (await copyService.ListByBookAsync(id)).ToList()
            : new List<BookCopyDTO>();
        return View(book);
    }
    public async Task<IActionResult> Create()
    {
        await PrepareForm();
        return View(new BookDTO { IsActive = true, PublicationYear = (short)DateTime.Today.Year });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Fields)] BookDTO book, string? submitAction = null)
    {
        ValidateInput(book);
        if (ModelState.IsValid)
            try
            {
                var id = await _books.AddAsync(book);
                if (string.Equals(submitAction, "save_new", StringComparison.OrdinalIgnoreCase))
                {
                    TempData["SuccessMessage"] = "Thêm đầu sách thành công! Tiếp tục nhập đầu sách mới.";
                    return RedirectToAction(nameof(Create));
                }
                if (string.Equals(submitAction, "save_edit", StringComparison.OrdinalIgnoreCase))
                {
                    TempData["SuccessMessage"] = "Thêm đầu sách thành công! Tiếp tục cập nhật thông tin chi tiết.";
                    return RedirectToAction(nameof(Edit), new { id });
                }
                TempData["SuccessMessage"] = "Thêm đầu sách thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex) { AddError(ex); }
        await PrepareForm(book);
        return View(book);
    }
    public async Task<IActionResult> Edit(int id)
    {
        if (id <= 0)
            return NotFound();
        var book = await _books.GetAsync(id);
        if (book == null)
            return NotFound();
        await PrepareForm(book);
        return View(book);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("BookId," + Fields)] BookDTO book, IFormFile? coverImageFile = null, bool removeCoverImage = false)
    {
        if (id <= 0 || id != book.BookId)
            return BadRequest();
        var saved = await _books.GetAsync(id);
        if (saved == null)
            return NotFound();

        if (coverImageFile != null && coverImageFile.Length > 0)
        {
            var ext = Path.GetExtension(coverImageFile.FileName).ToLowerInvariant();
            var allowedExts = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
            if (!allowedExts.Contains(ext))
                ModelState.AddModelError(nameof(BookDTO.CoverImagePath), "Chỉ hỗ trợ ảnh định dạng .jpg, .jpeg, .png, .webp hoặc .gif.");
            else if (coverImageFile.Length > 5 * 1024 * 1024)
                ModelState.AddModelError(nameof(BookDTO.CoverImagePath), "Dung lượng ảnh bìa tối đa 5 MB.");
            else
            {
                var env = HttpContext.RequestServices.GetService<IWebHostEnvironment>();
                var webRoot = !string.IsNullOrWhiteSpace(env?.WebRootPath)
                    ? env.WebRootPath
                    : Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                var uploadDir = Path.Combine(webRoot, "uploads", "books");
                Directory.CreateDirectory(uploadDir);
                var fileName = $"{Guid.NewGuid():N}{ext}";
                var filePath = Path.Combine(uploadDir, fileName);
                await using (var stream = new FileStream(filePath, FileMode.Create))
                    await coverImageFile.CopyToAsync(stream);
                book.CoverImagePath = $"/uploads/books/{fileName}";
            }
        }
        else if (removeCoverImage)
        {
            book.CoverImagePath = null;
        }
        else if (string.IsNullOrWhiteSpace(book.CoverImagePath))
        {
            book.CoverImagePath = saved.CoverImagePath;
        }

        ValidateInput(book);
        if (ModelState.IsValid)
            try
            {
                await _books.UpdateAsync(book);
                TempData["SuccessMessage"] = "Cập nhật đầu sách thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex) { AddError(ex); }
        await PrepareForm(book);
        return View(book);
    }
    public async Task<IActionResult> ChangeStatus(int id, bool? active)
    {
        if (id <= 0 || !active.HasValue || !ModelState.IsValid)
            return BadRequest();
        var book = await _books.GetAsync(id);
        if (book == null)
            return NotFound();
        return View("_ManagementStatus", new ManagementStatusViewModel { Id = id, DisplayName = book.Title, FieldName = "active", Enabled = active.Value, ActionLabel = active.Value ? "Kích hoạt đầu sách" : "Ngừng sử dụng đầu sách" });
    }
    [HttpPost, ActionName("ChangeStatus"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatusConfirmed(int id, bool? active)
    {
        if (id <= 0 || !active.HasValue || !ModelState.IsValid)
            return BadRequest();
        try
        {
            await _books.SetActiveAsync(id, active.Value);
            TempData["SuccessMessage"] = active.Value ? "Đã kích hoạt đầu sách." : "Đã ngừng sử dụng đầu sách.";
        }
        catch (Exception ex) { TempData["ErrorMessage"] = Friendly(ex); }
        return RedirectToAction(nameof(Index));
    }
    public async Task<IActionResult> Delete(int id)
    {
        if (id <= 0)
            return NotFound();
        var book = await _books.GetAsync(id);
        if (book == null)
            return NotFound();
        ViewBag.InUse = await _books.InUseAsync(id);
        return View(book);
    }
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (id <= 0 || !ModelState.IsValid)
            return BadRequest();
        try
        {
            await _books.SetActiveAsync(id, false);
            TempData["SuccessMessage"] = "Đã xóa mềm đầu sách (ngừng sử dụng)!";
        }
        catch (Exception ex) { TempData["ErrorMessage"] = Friendly(ex); }
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickAddAuthor([FromForm] string? authorName)
    {
        var name = authorName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { success = false, message = "Vui lòng nhập tên tác giả." });
        try
        {
            var id = await _authors.AddAsync(new SLib23T1080004.Models.Entities.Author
            {
                AuthorName = name,
                IsActive = true
            });
            return Json(new { success = true, authorId = id, authorName = name });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = Friendly(ex) });
        }
    }
    private void ValidateInput(BookDTO book)
    {
        foreach (var error in _books.ValidateInput(book))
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
    private static string Friendly(Exception ex) => ex is InvalidOperationException or ValidationException ? ex.Message : "Không thể thực hiện thao tác. Vui lòng thử lại.";
    private async Task PrepareForm(BookDTO? book = null)
    {
        var authors = (await _authors.ListAsync()).OrderBy(a => a.AuthorName).ToList();
        var categories = (await _categories.ListAsync()).OrderBy(c => c.CategoryName).ToList();
        ViewBag.Publishers = new SelectList(await _publishers.ListAsync(), "PublisherId", "PublisherName", book?.PublisherId);
        ViewBag.Languages = new SelectList(await _languages.ListAsync(), "LanguageId", "LanguageName", book?.LanguageId);
        ViewBag.Authors = new MultiSelectList(authors, "AuthorId", "AuthorName", book?.AuthorIds);
        ViewBag.Categories = new MultiSelectList(categories, "CategoryId", "CategoryName", book?.CategoryIds);
        ViewBag.AllAuthors = authors;
        ViewBag.AllCategories = categories;
        if (book?.BookId > 0)
        {
            var saved = await _books.GetAsync(book.BookId);
            if (saved != null)
            {
                book.IsActive = saved.IsActive;
                book.CreatedAt = saved.CreatedAt;
                book.UpdatedAt = saved.UpdatedAt;
            }
        }
    }
}
