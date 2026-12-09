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

    public class LanguageController : Controller
    {
        private readonly LanguageService _languageService;

        public LanguageController(LanguageService languageService)
        {
            _languageService = languageService;
        }

        // GET: Language
        public async Task<IActionResult> Index()
        {
            try
            {
                var languages = await _languageService.ListAsync();
                return View(languages);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Không thể tải danh sách ngôn ngữ: " + ex.Message;
                return View(new List<Language>());
            }
        }

        // GET: Language/Create
        public IActionResult Create()
        {
            return View(new Language { IsActive = true });
        }

        // POST: Language/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("LanguageCode,LanguageName,IsActive")] Language language)
        {
            foreach (var error in _languageService.ValidateInput(language))
            {
                foreach (var field in error.MemberNames)
                    ModelState.AddModelError(field, error.ErrorMessage ?? "Dữ liệu không hợp lệ.");
            }
            if (!ModelState.IsValid)
            {
                return View(language);
            }

            try
            {
                await _languageService.AddAsync(language);
                TempData["SuccessMessage"] = "Thêm ngôn ngữ thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(language);
            }
        }

        // GET: Language/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            if (id <= 0) return NotFound();

            var language = await _languageService.GetAsync(id);
            if (language == null) return NotFound();

            return View(language);
        }

        // POST: Language/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("LanguageId,LanguageCode,LanguageName,IsActive")] Language language)
        {
            if (id <= 0 || id != language.LanguageId) return BadRequest();

            foreach (var error in _languageService.ValidateInput(language))
            {
                foreach (var field in error.MemberNames)
                    ModelState.AddModelError(field, error.ErrorMessage ?? "Dữ liệu không hợp lệ.");
            }
            if (!ModelState.IsValid)
            {
                return View(language);
            }

            try
            {
                await _languageService.UpdateAsync(language);
                TempData["SuccessMessage"] = "Cập nhật ngôn ngữ thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(language);
            }
        }

        // GET: Language/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            if (id <= 0) return NotFound();

            var language = await _languageService.GetAsync(id);
            if (language == null) return NotFound();

            ViewBag.InUse = await _languageService.InUseAsync(id);
            return View(language);
        }

        // POST: Language/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (id <= 0) return BadRequest();
            try
            {
                await _languageService.DeleteAsync(id);
                TempData["SuccessMessage"] = "Xóa ngôn ngữ thành công!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
