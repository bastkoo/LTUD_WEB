using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SLib23T1080004.BussinesLayer;
using SLib23T1080004.Models.Entities;
using SLib23T1080004.WebApp.Models;
using System.ComponentModel.DataAnnotations;

namespace SLib23T1080004.WebApp.Controllers;
[Authorize(Roles = WebUserRoles.Employee)]

public class MemberController : Controller
{

    private readonly MemberService _memberService;
    private readonly MemberTypeService _memberTypeService;
    private const string InputFields = "MemberCode,MemberTypeId,FullName,DateOfBirth,Gender,Email,Phone,Address,Organization,Notes";
    public MemberController(MemberService memberService, MemberTypeService memberTypeService)
    {
        _memberService = memberService;
        _memberTypeService = memberTypeService;
    }

    public async Task<IActionResult> Index(string? name = null, int? memberTypeId = null, string? status = null, int page = 1, int pageSize = 10)
    {
        var model = new MemberIndexViewModel { Name = name?.Trim(), MemberTypeId = memberTypeId, Status = status };
        try
        {
            model.MemberTypes = await _memberTypeService.ListAsync();
            if (ModelState.IsValid)
                model.Result = await _memberService.SearchAsync(name, memberTypeId, status, page, pageSize);
        }
        catch (ValidationException ex) { ModelState.AddModelError(string.Empty, ex.Message); }
        catch (Exception) { ModelState.AddModelError(string.Empty, "Không thể tải danh sách độc giả. Vui lòng thử lại."); }
        return View(model);
    }

    public async Task<IActionResult> Details(int id)
    {
        if (id <= 0) return NotFound();
        var member = await _memberService.GetAsync(id);
        return member == null ? NotFound() : View(member);
    }

    public async Task<IActionResult> Create()
    {
        await PrepareForm();
        return View(_memberService.CreateDefaults());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(InputFields)] Member member)
    {
        ValidateInput(member);
        if (ModelState.IsValid)
        {
            try
            {
                await _memberService.AddAsync(member);
                TempData["SuccessMessage"] = "Cấp thẻ độc giả thành công! Thẻ có thời hạn 1 năm.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex) { AddError(ex); }
        }
        await PrepareForm(member);
        return View(member);
    }

    public async Task<IActionResult> Edit(int id)
    {
        if (id <= 0) return NotFound();
        var member = await _memberService.GetAsync(id);
        if (member == null) return NotFound();
        await PrepareForm(member);
        return View(member);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("MemberId," + InputFields)] Member member)
    {
        if (id <= 0 || id != member.MemberId) return BadRequest();
        if (await _memberService.GetAsync(id) == null) return NotFound();
        ValidateInput(member);
        if (ModelState.IsValid)
        {
            try
            {
                await _memberService.UpdateAsync(member);
                TempData["SuccessMessage"] = "Cập nhật hồ sơ độc giả thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex) { AddError(ex); }
        }
        await PrepareForm(member);
        return View(member);
    }

    public async Task<IActionResult> ChangeStatus(int id, bool? locked)
    {
        if (id <= 0 || !locked.HasValue || !ModelState.IsValid) return BadRequest();
        var member = await _memberService.GetAsync(id);
        if (member == null) return NotFound();
        return View(new MemberStatusViewModel { Member = member, Locked = locked.Value });
    }

    [HttpPost, ActionName("ChangeStatus"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatusConfirmed(int id, bool? locked)
    {
        if (id <= 0 || !locked.HasValue || !ModelState.IsValid) return BadRequest();
        try
        {
            await _memberService.SetLockedAsync(id, locked.Value);
            TempData["SuccessMessage"] = locked.Value ? "Đã khóa độc giả." : "Đã mở khóa độc giả. Thẻ hết hạn cần được gia hạn để tiếp tục sử dụng.";
        }
        catch (Exception ex) { TempData["ErrorMessage"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Renew(int id)
    {
        if (id <= 0) return NotFound();
        var member = await _memberService.GetAsync(id);
        if (member == null) return NotFound();
        try
        {
            return View(new MemberRenewViewModel { Member = member, NewExpiredAt = _memberService.CalculateRenewalDate(member.ExpiredAt) });
        }
        catch (ValidationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost, ActionName("Renew"), ValidateAntiForgeryToken]
    public async Task<IActionResult> RenewConfirmed(int id)
    {
        if (id <= 0 || !ModelState.IsValid) return BadRequest();
        try
        {
            await _memberService.RenewCardAsync(id);
            TempData["SuccessMessage"] = "Đã gia hạn thẻ thêm 1 năm.";
        }
        catch (Exception ex) { TempData["ErrorMessage"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        if (id <= 0) return NotFound();
        var member = await _memberService.GetAsync(id);
        if (member == null) return NotFound();
        ViewBag.InUse = await _memberService.InUseAsync(id);
        return View(member);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (id <= 0 || !ModelState.IsValid) return BadRequest();
        try
        {
            await _memberService.DeleteAsync(id);
            TempData["SuccessMessage"] = "Xóa độc giả thành công!";
        }
        catch (Exception ex) { TempData["ErrorMessage"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    private void ValidateInput(Member member)
    {
        foreach (var error in _memberService.ValidateInput(member))
            foreach (var field in error.MemberNames)
                ModelState.AddModelError(field, error.ErrorMessage ?? "Dữ liệu không hợp lệ.");
    }

    private void AddError(Exception ex)
    {
        if (ex is ValidationException validation && validation.ValidationResult.MemberNames.Any())
        {
            foreach (var field in validation.ValidationResult.MemberNames)
                ModelState.AddModelError(field, validation.Message);
        }
        else ModelState.AddModelError(string.Empty, ex is InvalidOperationException ? ex.Message : "Không thể lưu độc giả. Vui lòng thử lại.");
    }

    private async Task PrepareForm(Member? member = null)
    {
        var types = await _memberTypeService.ListAsync();
        ViewBag.MemberTypes = new SelectList(types, "MemberTypeId", "TypeName", member?.MemberTypeId);
        if (member == null) return;
        var saved = member.MemberId > 0 ? await _memberService.GetAsync(member.MemberId) : _memberService.CreateDefaults();
        if (saved == null) return;
        member.RegisteredAt = saved.RegisteredAt;
        member.ExpiredAt = saved.ExpiredAt;
        member.MemberStatus = saved.MemberStatus;
    }
}
