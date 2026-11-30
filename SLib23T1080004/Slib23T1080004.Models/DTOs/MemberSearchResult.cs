namespace SLib23T1080004.Models.DTOs;

public class MemberSearchResult
{
    public IReadOnlyList<MemberDTO> Items { get; set; } = Array.Empty<MemberDTO>();
    public int TotalCount { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
}
