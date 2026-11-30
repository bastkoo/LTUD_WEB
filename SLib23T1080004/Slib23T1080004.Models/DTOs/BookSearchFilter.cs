namespace SLib23T1080004.Models.DTOs;
public class BookSearchFilter
{
    public string? Keyword
    {
        get; set;
    }
    public int? PublisherId
    {
        get; set;
    }
    public int? LanguageId
    {
        get; set;
    }
    public int? AuthorId
    {
        get; set;
    }
    public int? CategoryId
    {
        get; set;
    }
    public bool? IsActive
    {
        get; set;
    }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
