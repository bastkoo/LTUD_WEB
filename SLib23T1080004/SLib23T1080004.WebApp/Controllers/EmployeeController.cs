using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SLib23T1080004.BussinesLayer;
using SLib23T1080004.Models.Entities;
using SLib23T1080004.WebApp.Models;
using System.ComponentModel.DataAnnotations;
namespace SLib23T1080004.WebApp.Controllers;
[Authorize(Roles = WebUserRoles.Employee)]

public class EmployeeController : Controller
{
    private readonly EmployeeService _employees;
    private const string Fields = "FirstName,LastName,DateOfBirth,Email,Phone,Address";
    public EmployeeController(EmployeeService employees) => _employees = employees;
    public async Task<IActionResult> Index(string? keyword = null, bool? isWorking = null, int page = 1, int pageSize = 10)
    {
        var model = new EmployeeIndexViewModel { Keyword = keyword?.Trim(), IsWorking = isWorking };
        try
        {
            if (ModelState.IsValid)
                model.Result = await _employees.SearchAsync(keyword, isWorking, page, pageSize);
        }
        catch (ValidationException ex) { ModelState.AddModelError("", ex.Message); }
        catch (Exception) { ModelState.AddModelError("", "Không thể tải danh sách nhân viên. Vui lòng thử lại."); }
        return View(model);
    }
    public async Task<IActionResult> Details(int id)
    {
        if (id <= 0)
            return NotFound();
        var employee = await _employees.GetAsync(id);
        return employee == null ? NotFound() : View(employee);
    }
    public IActionResult Create() => View(new Employee { IsWorking = true });
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Fields + ",Password")] Employee employee)
    {
        ValidateInput(employee);
        if (ModelState.IsValid)
            try
            {
                await _employees.AddAsync(employee);
                TempData["SuccessMessage"] = "Thêm nhân viên thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex) { AddError(ex); }
        employee.Password = null;
        ModelState.SetModelValue("Password", string.Empty, string.Empty);
        return View(employee);
    }
    public async Task<IActionResult> Edit(int id)
    {
        if (id <= 0)
            return NotFound();
        var employee = await _employees.GetAsync(id);
        return employee == null ? NotFound() : View(employee);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("EmployeeId," + Fields)] Employee employee)
    {
        if (id <= 0 || id != employee.EmployeeId)
            return BadRequest();
        var saved = await _employees.GetAsync(id);
        if (saved == null)
            return NotFound();
        ValidateInput(employee);
        if (ModelState.IsValid)
            try
            {
                await _employees.UpdateAsync(employee);
                TempData["SuccessMessage"] = "Cập nhật hồ sơ nhân viên thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex) { AddError(ex); }
        employee.IsWorking = saved.IsWorking;
        employee.Password = null;
        return View(employee);
    }
    public async Task<IActionResult> ChangeStatus(int id, bool? working)
    {
        if (id <= 0 || !working.HasValue || !ModelState.IsValid)
            return BadRequest();
        var employee = await _employees.GetAsync(id);
        if (employee == null)
            return NotFound();
        return View("_ManagementStatus", new ManagementStatusViewModel { Id = id, DisplayName = employee.FullName, FieldName = "working", Enabled = working.Value, ActionLabel = working.Value ? "Khôi phục làm việc" : "Chuyển trạng thái nghỉ việc" });
    }
    [HttpPost, ActionName("ChangeStatus"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatusConfirmed(int id, bool? working)
    {
        if (id <= 0 || !working.HasValue || !ModelState.IsValid)
            return BadRequest();
        try
        {
            await _employees.SetWorkingAsync(id, working.Value);
            TempData["SuccessMessage"] = working.Value ? "Đã khôi phục trạng thái làm việc." : "Đã chuyển nhân viên sang trạng thái nghỉ việc.";
        }
        catch (Exception ex) { TempData["ErrorMessage"] = Friendly(ex); }
        return RedirectToAction(nameof(Index));
    }
    public async Task<IActionResult> ChangePassword(int id)
    {
        if (id <= 0)
            return NotFound();
        var employee = await _employees.GetAsync(id);
        if (employee == null)
            return NotFound();
        return View(new EmployeePasswordViewModel { EmployeeId = id, FullName = employee.FullName });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(int id, [Bind("EmployeeId,Password,ConfirmPassword")] EmployeePasswordViewModel model)
    {
        if (id <= 0 || id != model.EmployeeId)
            return BadRequest();
        var employee = await _employees.GetAsync(id);
        if (employee == null)
            return NotFound();
        if (ModelState.IsValid)
            try
            {
                await _employees.ChangePasswordAsync(id, model.Password, model.ConfirmPassword);
                TempData["SuccessMessage"] = "Đổi mật khẩu nhân viên thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex) { AddError(ex); }
        model.FullName = employee.FullName;
        model.Password = null;
        model.ConfirmPassword = null;
        ModelState.SetModelValue("Password", string.Empty, string.Empty);
        ModelState.SetModelValue("ConfirmPassword", string.Empty, string.Empty);
        return View(model);
    }
    public async Task<IActionResult> Delete(int id)
    {
        if (id <= 0)
            return NotFound();
        var employee = await _employees.GetAsync(id);
        if (employee == null)
            return NotFound();
        ViewBag.InUse = await _employees.InUseAsync(id);
        return View(employee);
    }
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (id <= 0 || !ModelState.IsValid)
            return BadRequest();
        try
        {
            await _employees.DeleteAsync(id);
            TempData["SuccessMessage"] = "Xóa nhân viên thành công!";
        }
        catch (Exception ex) { TempData["ErrorMessage"] = Friendly(ex); }
        return RedirectToAction(nameof(Index));
    }
    private void ValidateInput(Employee employee)
    {
        foreach (var error in _employees.ValidateInput(employee))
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
}
