using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SLib23T1080004.BussinesLayer;
using SLib23T1080004.Models.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SLib23T1080004.WebApp.Controllers
{
    [Authorize(Roles = WebUserRoles.Employee)]

    public class CategoriesController : Controller
    {
        private readonly CategoryService _categoryService;

        public CategoriesController(CategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        // GET: Categories
        public async Task<IActionResult> Index()
        {
            try
            {
                var categories = await _categoryService.ListAsync();
                return View(categories);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Không thể tải danh sách thể loại: " + ex.Message;
                return View(new List<Category>());
            }
        }

        // GET: Categories/Create
        public async Task<IActionResult> Create()
        {
            var all = await _categoryService.ListAsync();
            ViewBag.ParentCategories = new SelectList(all, "CategoryId", "CategoryName");
            return View(new Category { IsActive = true });
        }

        // POST: Categories/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("CategoryName,ParentCategoryId,Description,IsActive")] Category category)
        {
            foreach (var error in _categoryService.ValidateInput(category))
            {
                foreach (var field in error.MemberNames)
                    ModelState.AddModelError(field, error.ErrorMessage ?? "Dữ liệu không hợp lệ.");
            }
            if (!ModelState.IsValid)
            {
                var all = await _categoryService.ListAsync();
                ViewBag.ParentCategories = new SelectList(all, "CategoryId", "CategoryName", category.ParentCategoryId);
                return View(category);
            }

            try
            {
                await _categoryService.AddAsync(category);
                TempData["SuccessMessage"] = "Thêm thể loại thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                var all = await _categoryService.ListAsync();
                ViewBag.ParentCategories = new SelectList(all, "CategoryId", "CategoryName", category.ParentCategoryId);
                return View(category);
            }
        }

        // GET: Categories/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            if (id <= 0) return NotFound();

            var category = await _categoryService.GetAsync(id);
            if (category == null) return NotFound();

            var all = (await _categoryService.ListAsync()).Where(c => c.CategoryId != id);
            ViewBag.ParentCategories = new SelectList(all, "CategoryId", "CategoryName", category.ParentCategoryId);

            return View(category);
        }

        // POST: Categories/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("CategoryId,CategoryName,ParentCategoryId,Description,IsActive")] Category category)
        {
            if (id <= 0 || id != category.CategoryId) return BadRequest();

            foreach (var error in _categoryService.ValidateInput(category))
            {
                foreach (var field in error.MemberNames)
                    ModelState.AddModelError(field, error.ErrorMessage ?? "Dữ liệu không hợp lệ.");
            }
            if (!ModelState.IsValid)
            {
                var all = (await _categoryService.ListAsync()).Where(c => c.CategoryId != id);
                ViewBag.ParentCategories = new SelectList(all, "CategoryId", "CategoryName", category.ParentCategoryId);
                return View(category);
            }

            try
            {
                await _categoryService.UpdateAsync(category);
                TempData["SuccessMessage"] = "Cập nhật thể loại thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                var all = (await _categoryService.ListAsync()).Where(c => c.CategoryId != id);
                ViewBag.ParentCategories = new SelectList(all, "CategoryId", "CategoryName", category.ParentCategoryId);
                return View(category);
            }
        }

        // GET: Categories/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            if (id <= 0) return NotFound();

            var category = await _categoryService.GetAsync(id);
            if (category == null) return NotFound();

            ViewBag.InUse = await _categoryService.InUseAsync(id);
            return View(category);
        }

        // POST: Categories/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (id <= 0) return BadRequest();
            try
            {
                await _categoryService.DeleteAsync(id);
                TempData["SuccessMessage"] = "Xóa thể loại thành công!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
