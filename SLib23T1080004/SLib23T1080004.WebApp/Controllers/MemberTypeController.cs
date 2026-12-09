using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SLib23T1080004.BussinesLayer;
using SLib23T1080004.Models.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SLib23T1080004.WebApp.Controllers
{
    [Authorize(Roles = WebUserRoles.Employee)]

    public class MemberTypeController : Controller
    {
        private readonly MemberTypeService _memberTypeService;

        public MemberTypeController(MemberTypeService memberTypeService)
        {
            _memberTypeService = memberTypeService;
        }

        // GET: MemberType
        public async Task<IActionResult> Index()
        {
            try
            {
                var types = await _memberTypeService.ListAsync();
                return View(types);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Không thể tải danh sách loại độc giả: " + ex.Message;
                return View(new List<MemberType>());
            }
        }

        // GET: MemberType/Create
        public IActionResult Create()
        {
            return View(new MemberType
            {
                IsActive = true,
                MaxActiveLoans = 3,
                LoanPeriodDays = 14,
                MaxRenewals = 1
            });
        }

        // POST: MemberType/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("TypeName,MaxActiveLoans,LoanPeriodDays,MaxRenewals,IsActive")] MemberType memberType)
        {
            foreach (var error in _memberTypeService.ValidateInput(memberType))
            {
                foreach (var field in error.MemberNames)
                    ModelState.AddModelError(field, error.ErrorMessage ?? "Dữ liệu không hợp lệ.");
            }
            if (!ModelState.IsValid)
            {
                return View(memberType);
            }

            try
            {
                await _memberTypeService.AddAsync(memberType);
                TempData["SuccessMessage"] = "Thêm loại độc giả thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(memberType);
            }
        }

        // GET: MemberType/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            if (id <= 0) return NotFound();

            var type = await _memberTypeService.GetAsync(id);
            if (type == null) return NotFound();

            return View(type);
        }

        // POST: MemberType/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("MemberTypeId,TypeName,MaxActiveLoans,LoanPeriodDays,MaxRenewals,IsActive")] MemberType memberType)
        {
            if (id <= 0 || id != memberType.MemberTypeId) return BadRequest();

            foreach (var error in _memberTypeService.ValidateInput(memberType))
            {
                foreach (var field in error.MemberNames)
                    ModelState.AddModelError(field, error.ErrorMessage ?? "Dữ liệu không hợp lệ.");
            }
            if (!ModelState.IsValid)
            {
                return View(memberType);
            }

            try
            {
                await _memberTypeService.UpdateAsync(memberType);
                TempData["SuccessMessage"] = "Cập nhật loại độc giả thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(memberType);
            }
        }

        // GET: MemberType/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            if (id <= 0) return NotFound();

            var type = await _memberTypeService.GetAsync(id);
            if (type == null) return NotFound();

            ViewBag.InUse = await _memberTypeService.InUseAsync(id);
            return View(type);
        }

        // POST: MemberType/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (id <= 0) return BadRequest();
            try
            {
                await _memberTypeService.DeleteAsync(id);
                TempData["SuccessMessage"] = "Xóa loại độc giả thành công!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
