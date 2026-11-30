using SLib23T1080004.Models.Entities;
namespace SLib23T1080004.Models.DTOs;
public class BookDTO : Book
{
    public string? PublisherName
    {
        get; set;
    }
    public string? LanguageName
    {
        get; set;
    }
    public string? AuthorNames
    {
        get; set;
    }
    public string? CategoryNames
    {
        get; set;
    }
    public int CopyCount
    {
        get; set;
    }
    public int AvailableCopyCount
    {
        get; set;
    }
    public int[] AuthorIds { get; set; } = Array.Empty<int>();
    public int[] CategoryIds { get; set; } = Array.Empty<int>();
}
