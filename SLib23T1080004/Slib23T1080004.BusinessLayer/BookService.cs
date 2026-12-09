using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using SLib23T1080004.DataLayer.Interfaces;
using SLib23T1080004.Models.DTOs;
namespace SLib23T1080004.BussinesLayer;
public class BookService
{
    private readonly IBookRepository _books;
    private readonly IPublisherRepository _publishers;
    private readonly ILanguageRepository _languages;
    private readonly IAuthorRepository _authors;
    private readonly ICategoryRepository _categories;
    public BookService(IBookRepository books, IPublisherRepository publishers, ILanguageRepository languages, IAuthorRepository authors, ICategoryRepository categories)
    {
        _books = books;
        _publishers = publishers;
        _languages = languages;
        _authors = authors;
        _categories = categories;
    }
    public async Task<PagedResult<BookDTO>> SearchAsync(BookSearchFilterDTO filter)
    {
        filter.Keyword = Clean(filter.Keyword);
        if (filter.Keyword?.Length > 200)
            throw new ValidationException("Từ khóa tìm kiếm tối đa 200 ký tự.");
        if (new[] { filter.PublisherId, filter.LanguageId, filter.AuthorId, filter.CategoryId }.Any(id => id.HasValue && id <= 0))
            throw new ValidationException("Bộ lọc sách không hợp lệ.");
        filter.PageSize = Math.Clamp(filter.PageSize, 1, 100);
        var count = await _books.CountAsync(filter);
        filter.Page = Math.Clamp(filter.Page, 1, Math.Max(1, (int)Math.Ceiling(count / (double)filter.PageSize)));
        return new PagedResult<BookDTO> { Items = (await _books.SearchAsync(filter)).ToList(), TotalCount = count, Page = filter.Page, PageSize = filter.PageSize };
    }
    public async Task<BookDTO?> GetAsync(int id)
    {
        CheckId(id);
        return await _books.GetAsync(id);
    }
    public async Task<int> AddAsync(BookDTO book)
    {
        ValidateAndThrow(book);
        await ValidateReferences(book, 0);
        book.IsActive = true;
        book.CreatedAt = DateTime.Now;
        book.UpdatedAt = null;
        var id = await _books.AddAsync(book);
        if (id <= 0)
            throw new InvalidOperationException("Không thể thêm đầu sách.");
        return id;
    }
    public async Task<bool> UpdateAsync(BookDTO book)
    {
        ValidateAndThrow(book);
        var saved = await Require(book.BookId);
        await ValidateReferences(book, book.BookId);
        book.IsActive = saved.IsActive;
        book.CreatedAt = saved.CreatedAt;
        book.UpdatedAt = DateTime.Now;
        if (!await _books.UpdateAsync(book))
            throw new InvalidOperationException("Không thể cập nhật đầu sách.");
        return true;
    }
    public async Task<bool> SetActiveAsync(int id, bool active)
    {
        await Require(id);
        if (!await _books.SetActiveAsync(id, active))
            throw new InvalidOperationException("Không thể đổi trạng thái đầu sách.");
        return true;
    }
    public async Task<bool> InUseAsync(int id)
    {
        CheckId(id);
        return await _books.InUsedAsync(id);
    }
    public async Task<bool> DeleteAsync(int id)
    {
        await Require(id);
        if (await _books.InUsedAsync(id))
            throw new InvalidOperationException("Không thể xóa đầu sách đã có bản sao. Có thể ngừng sử dụng đầu sách.");
        if (!await _books.DeleteAsync(id))
            throw new InvalidOperationException("Không thể xóa đầu sách do hồ sơ đã thay đổi hoặc có dữ liệu liên quan.");
        return true;
    }
    private async Task<BookDTO> Require(int id)
    {
        CheckId(id);
        return await _books.GetAsync(id) ?? throw new InvalidOperationException("Đầu sách không tồn tại.");
    }
    private async Task ValidateReferences(BookDTO book, int excludedId)
    {
        if (book.PublisherId.HasValue && await _publishers.GetAsync(book.PublisherId.Value) == null)
            throw FieldError("PublisherId", "Nhà xuất bản không tồn tại.");
        if (book.LanguageId.HasValue && await _languages.GetAsync(book.LanguageId.Value) == null)
            throw FieldError("LanguageId", "Ngôn ngữ không tồn tại.");
        foreach (var id in book.AuthorIds)
            if (await _authors.GetAsync(id) == null)
                throw FieldError("AuthorIds", "Tác giả đã chọn không tồn tại.");
        foreach (var id in book.CategoryIds)
            if (await _categories.GetAsync(id) == null)
                throw FieldError("CategoryIds", "Thể loại đã chọn không tồn tại.");
        if (book.ISBN != null && await _books.IsbnExistsAsync(book.ISBN, excludedId))
            throw FieldError("ISBN", "ISBN đã tồn tại.");
    }
    public IReadOnlyList<ValidationResult> ValidateInput(BookDTO? book)
    {
        var errors = new List<ValidationResult>();
        void Error(string field, string message) => errors.Add(new ValidationResult(message, new[] { field }));
        if (book == null)
        {
            Error("", "Thông tin sách không được để trống.");
            return errors;
        }
        void Text(string? value, string field, string label, int max, bool multiline = false)
        {
            if (value?.Length > max)
                Error(field, $"{label} tối đa {max} ký tự.");
            if (value?.Any(c => char.IsControl(c) && !(multiline && (c == '\n' || c == '\r' || c == '\t'))) == true)
                Error(field, $"{label} chứa ký tự không hợp lệ.");
        }
        book.Title = book.Title?.Trim() ?? string.Empty;
        book.Subtitle = Clean(book.Subtitle);
        book.ISBN = Clean(book.ISBN);
        book.Edition = Clean(book.Edition);
        book.Description = Clean(book.Description);
        book.CoverImagePath = Clean(book.CoverImagePath);
        book.AuthorIds = (book.AuthorIds ?? Array.Empty<int>()).Distinct().ToArray();
        book.CategoryIds = (book.CategoryIds ?? Array.Empty<int>()).Distinct().ToArray();
        if (book.Title.Length == 0)
            Error("Title", "Tiêu đề sách không được để trống.");
        Text(book.Title, "Title", "Tiêu đề", 300);
        Text(book.ISBN, "ISBN", "ISBN", 32);
        Text(book.Subtitle, "Subtitle", "Phụ đề", 300);
        Text(book.Edition, "Edition", "Phiên bản", 100);
        Text(book.Description, "Description", "Mô tả", 5000, true);
        Text(book.CoverImagePath, "CoverImagePath", "Đường dẫn ảnh bìa", 2048);
        if (book.PublicationYear.HasValue && (book.PublicationYear < 1 || book.PublicationYear > DateTime.Today.Year))
            Error("PublicationYear", "Năm xuất bản phải từ 1 đến năm hiện tại.");
        if (book.PageCount.HasValue && book.PageCount <= 0)
            Error("PageCount", "Số trang phải lớn hơn 0.");
        if (book.PublisherId.HasValue && book.PublisherId <= 0)
            Error("PublisherId", "Mã nhà xuất bản không hợp lệ.");
        if (book.LanguageId.HasValue && book.LanguageId <= 0)
            Error("LanguageId", "Mã ngôn ngữ không hợp lệ.");
        if (book.AuthorIds.Any(id => id <= 0) || book.AuthorIds.Length > 100)
            Error("AuthorIds", "Danh sách tác giả không hợp lệ (tối đa 100 tác giả).");
        if (book.CategoryIds.Any(id => id <= 0) || book.CategoryIds.Length > 100)
            Error("CategoryIds", "Danh sách thể loại không hợp lệ (tối đa 100 thể loại).");
        if (book.ISBN != null)
        {
            var isbn = book.ISBN.Replace("-", "").Replace(" ", "").ToUpperInvariant();
            if (!Regex.IsMatch(book.ISBN, @"\A[0-9Xx -]+\z") || !ValidIsbn(isbn))
                Error("ISBN", "ISBN phải là ISBN-10 hoặc ISBN-13 hợp lệ, bao gồm chữ số kiểm tra.");
            else
                book.ISBN = isbn;
        }
        if (book.CoverImagePath != null)
        {
            var path = book.CoverImagePath;
            var local = path.StartsWith('/') && !path.StartsWith("//") && !path.Contains('\\') && !path.Split('/').Contains("..");
            var remote = Uri.TryCreate(path, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) && !string.IsNullOrWhiteSpace(uri.Host);
            if (!local && !remote)
                Error("CoverImagePath", "Ảnh bìa phải là đường dẫn bắt đầu bằng / hoặc URL http/https hợp lệ.");
        }
        return errors;
    }
    private static bool ValidIsbn(string value)
    {
        if (value.Length == 10 && value.Take(9).All(char.IsAsciiDigit) && (char.IsAsciiDigit(value[9]) || value[9] == 'X'))
            return value.Select((c, i) => (c == 'X' ? 10 : c - '0') * (10 - i)).Sum() % 11 == 0;
        if (value.Length == 13 && value.All(char.IsAsciiDigit) && (value.StartsWith("978") || value.StartsWith("979")))
            return value.Select((c, i) => (c - '0') * (i % 2 == 0 ? 1 : 3)).Sum() % 10 == 0;
        return false;
    }
    private void ValidateAndThrow(BookDTO? book)
    {
        var errors = ValidateInput(book);
        if (errors.Count > 0)
            throw new ValidationException(errors[0], null, book);
    }
    private static ValidationException FieldError(string field, string message) => new(new ValidationResult(message, new[] { field }), null, null);
    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
    private static void CheckId(int id)
    {
        if (id <= 0)
            throw new ArgumentOutOfRangeException(nameof(id), "Mã đầu sách phải lớn hơn 0.");
    }
}
