using SLib23T1080004.Models.Entities;
using SLib23T1080004.Models.DTOs;

namespace SLib23T1080004.DataLayer.Interfaces
{
    public interface IMemberRepository
    {
        Task<int> CountAsync(string? name, int? memberTypeId, string? status);
        Task<IEnumerable<MemberDTO>> SearchAsync(string? name, int? memberTypeId, string? status, int page, int pageSize);
        Task<MemberDTO?> GetAsync(int id);
        Task<bool> MemberCodeExistsAsync(string code, int excludedId = 0);
        Task<int> AddAsync(Member member);
        Task<bool> UpdateAsync(Member member);
        Task<bool> SetLockedAsync(int id, bool locked);
        Task<bool> RenewCardAsync(int id, DateOnly today);
        Task<bool> DeleteAsync(int id);
        Task<bool> InUsedAsync(int id);
    }
}

