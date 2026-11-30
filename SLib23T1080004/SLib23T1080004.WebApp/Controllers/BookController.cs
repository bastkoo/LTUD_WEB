using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SLib23T1080004.BussinesLayer;
using SLib23T1080004.Models.DTOs;
using SLib23T1080004.WebApp.Models;
using System.ComponentModel.DataAnnotations;
namespace SLib23T1080004.WebApp.Controllers;
[Authorize]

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
    public async Task<IActionResult> Index([FromQuery] BookSearchFilter filter)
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
        return book == null ? NotFound() : View(book);
    }
    public async Task<IActionResult> Create()
    {
        await PrepareForm();
        return View(new BookDTO { IsActive = true, PublicationYear = (short)DateTime.Today.Year });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Fields)] BookDTO book)
    {
        ValidateInput(book);
        if (ModelState.IsValid)
            try
            {
                await _books.AddAsync(book);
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
    public async Task<IActionResult> Edit(int id, [Bind("BookId," + Fields)] BookDTO book)
    {
        if (id <= 0 || id != book.BookId)
            return BadRequest();
        if (await _books.GetAsync(id) == null)
            return NotFound();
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
            await _books.DeleteAsync(id);
            TempData["SuccessMessage"] = "Xóa đầu sách thành công!";
        }
        catch (Exception ex) { TempData["ErrorMessage"] = Friendly(ex); }
        return RedirectToAction(nameof(Index));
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
        ViewBag.Publishers = new SelectList(await _publishers.ListAsync(), "PublisherId", "PublisherName", book?.PublisherId);
        ViewBag.Languages = new SelectList(await _languages.ListAsync(), "LanguageId", "LanguageName", book?.LanguageId);
        ViewBag.Authors = new MultiSelectList(await _authors.ListAsync(), "AuthorId", "AuthorName", book?.AuthorIds);
        ViewBag.Categories = new MultiSelectList(await _categories.ListAsync(), "CategoryId", "CategoryName", book?.CategoryIds);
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
