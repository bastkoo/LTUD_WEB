using SLib23T1080004.Models.DTOs;
using SLib23T1080004.Models.Entities;
namespace SLib23T1080004.WebApp.Models;
public class BookIndexViewModel
{
    public BookSearchFilterDTO Filter { get; set; } = new();
    public PagedResult<BookDTO> Result { get; set; } = new();
    public IEnumerable<Publisher> Publishers { get; set; } = Array.Empty<Publisher>();
    public IEnumerable<Language> Languages { get; set; } = Array.Empty<Language>();
    public IEnumerable<Author> Authors { get; set; } = Array.Empty<Author>();
    public IEnumerable<Category> Categories { get; set; } = Array.Empty<Category>();
}
public class EmployeeIndexViewModel
{
    public string? Keyword
    {
        get; set;
    }
    public bool? IsWorking
    {
        get; set;
    }
    public PagedResult<EmployeeDTO> Result { get; set; } = new();
}
public class ManagementStatusViewModel
{
    public int Id
    {
        get; set;
    }
    public string DisplayName { get; set; } = string.Empty;
    public string FieldName { get; set; } = string.Empty;
    public bool Enabled
    {
        get; set;
    }
    public string ActionLabel { get; set; } = string.Empty;
}
public class ManagementPaginationViewModel
{
    public int Page
    {
        get; set;
    }
    public int PageSize
    {
        get; set;
    }
    public int TotalCount
    {
        get; set;
    }
    public int TotalPages
    {
        get; set;
    }
    public Dictionary<string, string> Filters { get; set; } = new();
}
public class EmployeePasswordViewModel
{
    public int EmployeeId
    {
        get; set;
    }
    public string? FullName
    {
        get; set;
    }
    public string? Password
    {
        get; set;
    }
    public string? ConfirmPassword
    {
        get; set;
    }
}
