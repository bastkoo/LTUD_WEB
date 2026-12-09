using SLib23T1080004.Models.DTOs;
using SLib23T1080004.Models.Entities;

namespace SLib23T1080004.WebApp.Models;

public class MemberIndexViewModel
{
    public string? Name { get; set; }
    public int? MemberTypeId { get; set; }
    public string? Status { get; set; }
    public IEnumerable<MemberType> MemberTypes { get; set; } = Array.Empty<MemberType>();
    public MemberSearchResultDTO Result { get; set; } = new();
}

public class MemberStatusViewModel
{
    public MemberDTO Member { get; set; } = new();
    public bool Locked { get; set; }
}

public class MemberRenewViewModel
{
    public MemberDTO Member { get; set; } = new();
    public DateOnly NewExpiredAt { get; set; }
}
