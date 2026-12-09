using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using SLib23T1080004.DataLayer.Interfaces;
using SLib23T1080004.Models.DTOs;
using SLib23T1080004.Models.Entities;

namespace SLib23T1080004.BussinesLayer;

public class MemberService
{
    private readonly IMemberRepository _memberRepository;
    private readonly IMemberTypeRepository _memberTypeRepository;
    private readonly TimeProvider _clock;
    public const int CardTermYears = 1;
    public static IReadOnlyDictionary<string, string> Statuses { get; } =
        new System.Collections.ObjectModel.ReadOnlyDictionary<string, string>(new Dictionary<string, string>
        {
            ["Active"] = "Đang hoạt động", ["Suspended"] = "Tạm khóa",
            ["Expired"] = "Hết hạn", ["Closed"] = "Đã đóng"
        });

    public MemberService(IMemberRepository memberRepository, IMemberTypeRepository memberTypeRepository, TimeProvider? clock = null)
    {
        _memberRepository = memberRepository ?? throw new ArgumentNullException(nameof(memberRepository));
        _memberTypeRepository = memberTypeRepository ?? throw new ArgumentNullException(nameof(memberTypeRepository));
        _clock = clock ?? TimeProvider.System;
    }

    public DateOnly Today => DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);
    public Member CreateDefaults() => new()
    {
        RegisteredAt = _clock.GetLocalNow().DateTime, ExpiredAt = Today.AddYears(CardTermYears),
        MemberStatus = "Active", Gender = "Male"
    };

    public async Task<MemberSearchResultDTO> SearchAsync(string? name = null, int? memberTypeId = null,
        string? status = null, int page = 1, int pageSize = 10)
    {
        name = Clean(name);
        status = Clean(status);
        if (name?.Length > 200) throw new ValidationException("Tên tìm kiếm không được vượt quá 200 ký tự.");
        if (memberTypeId.HasValue && memberTypeId <= 0) throw new ValidationException("Loại độc giả không hợp lệ.");
        if (status != null && !Statuses.ContainsKey(status)) throw new ValidationException("Trạng thái độc giả không hợp lệ.");
        pageSize = Math.Clamp(pageSize, 1, 100);
        var count = await _memberRepository.CountAsync(name, memberTypeId, status);
        var totalPages = Math.Max(1, (int)Math.Ceiling(count / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);
        var items = await _memberRepository.SearchAsync(name, memberTypeId, status, page, pageSize);
        return new MemberSearchResultDTO { Items = items.ToList(), TotalCount = count, Page = page, PageSize = pageSize };
    }

    public async Task<MemberDTO?> GetAsync(int id)
    {
        CheckId(id);
        return await _memberRepository.GetAsync(id);
    }

    public async Task<int> AddAsync(Member member)
    {
        ValidateAndThrow(member);
        await ValidateReferencesAsync(member, 0);
        var defaults = CreateDefaults();
        member.RegisteredAt = defaults.RegisteredAt;
        member.ExpiredAt = defaults.ExpiredAt;
        member.MemberStatus = defaults.MemberStatus;
        var id = await _memberRepository.AddAsync(member);
        if (id <= 0) throw new InvalidOperationException("Không thể thêm độc giả.");
        return id;
    }

    public async Task<bool> UpdateAsync(Member member)
    {
        ValidateAndThrow(member);
        CheckId(member.MemberId);
        var existing = await RequireMemberAsync(member.MemberId);
        await ValidateReferencesAsync(member, member.MemberId);
        // Bảo vệ các trường này ở service; SQL cập nhật cũng không ghi các cột này.
        member.RegisteredAt = existing.RegisteredAt;
        member.ExpiredAt = existing.ExpiredAt;
        member.MemberStatus = existing.MemberStatus;
        if (!await _memberRepository.UpdateAsync(member)) throw new InvalidOperationException("Không thể cập nhật hồ sơ độc giả.");
        return true;
    }

    public async Task<bool> SetLockedAsync(int id, bool locked)
    {
        await RequireMemberAsync(id);
        if (!await _memberRepository.SetLockedAsync(id, locked)) throw new InvalidOperationException("Không thể cập nhật trạng thái độc giả.");
        return true;
    }

    public DateOnly CalculateRenewalDate(DateOnly? expiredAt)
    {
        var start = expiredAt.HasValue && expiredAt.Value > Today ? expiredAt.Value : Today;
        if (start.Year >= 9999) throw new ValidationException("Hạn thẻ đã vượt giới hạn cho phép gia hạn.");
        return start.AddYears(CardTermYears);
    }

    public async Task<bool> RenewCardAsync(int id)
    {
        var member = await RequireMemberAsync(id);
        CalculateRenewalDate(member.ExpiredAt);
        if (!await _memberRepository.RenewCardAsync(id, Today)) throw new InvalidOperationException("Không thể gia hạn thẻ độc giả.");
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        await RequireMemberAsync(id);
        if (await _memberRepository.InUsedAsync(id))
            throw new InvalidOperationException("Không thể xóa độc giả vì đã có lịch sử mượn sách. Bạn có thể khóa độc giả.");
        if (!await _memberRepository.DeleteAsync(id)) throw new InvalidOperationException("Không thể xóa độc giả. Hồ sơ có thể đã bị xóa hoặc phát sinh phiếu mượn.");
        return true;
    }

    public async Task<bool> InUseAsync(int id)
    {
        CheckId(id);
        return await _memberRepository.InUsedAsync(id);
    }

    private async Task<MemberDTO> RequireMemberAsync(int id)
    {
        CheckId(id);
        return await _memberRepository.GetAsync(id) ?? throw new InvalidOperationException("Độc giả không tồn tại.");
    }

    private async Task ValidateReferencesAsync(Member member, int excludedId)
    {
        var type = await _memberTypeRepository.GetAsync(member.MemberTypeId);
        if (type == null) throw FieldError(nameof(Member.MemberTypeId), "Loại độc giả không tồn tại.");
        if (await _memberRepository.MemberCodeExistsAsync(member.MemberCode, excludedId))
            throw FieldError(nameof(Member.MemberCode), "Mã thẻ độc giả đã tồn tại.");
    }

    public IReadOnlyList<ValidationResult> ValidateInput(Member? member)
    {
        var errors = new List<ValidationResult>();
        void Error(string field, string text) => errors.Add(new ValidationResult(text, new[] { field }));
        if (member == null)
        {
            Error(string.Empty, "Thông tin độc giả không được để trống.");
            return errors;
        }
        void Text(string? value, string field, string label, int max, bool required = false, bool multiline = false)
        {
            if (required && string.IsNullOrWhiteSpace(value)) Error(field, $"{label} không được để trống.");
            if (value?.Length > max) Error(field, $"{label} không được vượt quá {max} ký tự.");
            if (value?.Any(c => char.IsControl(c) && !(multiline && (c == '\r' || c == '\n' || c == '\t'))) == true)
                Error(field, $"{label} chứa ký tự không hợp lệ.");
        }
        member.MemberCode = member.MemberCode?.Trim() ?? string.Empty;
        member.FullName = member.FullName?.Trim() ?? string.Empty;
        member.Email = Clean(member.Email);
        member.Phone = Clean(member.Phone);
        member.Address = Clean(member.Address);
        member.Organization = Clean(member.Organization);
        member.Notes = Clean(member.Notes);
        member.Gender = Clean(member.Gender);
        Text(member.MemberCode, nameof(Member.MemberCode), "Mã thẻ", 50, required: true);
        Text(member.FullName, nameof(Member.FullName), "Họ tên", 200, required: true);
        Text(member.Email, nameof(Member.Email), "Email", 254);
        Text(member.Phone, nameof(Member.Phone), "Số điện thoại", 30);
        Text(member.Address, nameof(Member.Address), "Địa chỉ", 500);
        Text(member.Organization, nameof(Member.Organization), "Đơn vị/lớp", 200);
        Text(member.Notes, nameof(Member.Notes), "Ghi chú", 2000, multiline: true);
        if (member.MemberCode.Length > 0 && !Regex.IsMatch(member.MemberCode, @"\A[A-Za-z0-9_-]+\z"))
            Error(nameof(Member.MemberCode), "Mã thẻ chỉ được chứa chữ cái không dấu, số, gạch ngang và gạch dưới.");
        if (member.MemberTypeId <= 0) Error(nameof(Member.MemberTypeId), "Vui lòng chọn loại độc giả.");
        if (member.DateOfBirth > Today) Error(nameof(Member.DateOfBirth), "Ngày sinh không được ở tương lai.");
        if (member.Gender != null && member.Gender is not ("Male" or "Female" or "Other"))
            Error(nameof(Member.Gender), "Giới tính không hợp lệ.");
        if (member.Email != null && !new EmailAddressAttribute().IsValid(member.Email)) Error(nameof(Member.Email), "Email không đúng định dạng.");
        if (member.Phone != null && (!Regex.IsMatch(member.Phone, @"\A\+?[0-9 ().-]+\z") ||
            member.Phone.Count(char.IsAsciiDigit) < 7 || member.Phone.Count(char.IsAsciiDigit) > 15))
            Error(nameof(Member.Phone), "Số điện thoại phải có từ 7 đến 15 chữ số và đúng định dạng.");
        return errors;
    }

    private void ValidateAndThrow(Member? member)
    {
        var errors = ValidateInput(member);
        if (errors.Count > 0) throw new ValidationException(errors[0], null, member);
    }
    private static ValidationException FieldError(string field, string message) =>
        new(new ValidationResult(message, new[] { field }), null, null);
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static void CheckId(int id)
    {
        if (id <= 0) throw new ArgumentOutOfRangeException(nameof(id), "Mã độc giả phải lớn hơn 0.");
    }
}
