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

    public class AuthorController : Controller
    {
        private readonly AuthorService _authorService;

        public AuthorController(AuthorService authorService)
        {
            _authorService = authorService;
        }

        // GET: Author
        public async Task<IActionResult> Index()
        {
            try
            {
                var authors = await _authorService.ListAsync();
                return View(authors);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Không thể tải danh sách tác giả: " + ex.Message;
                return View(new List<Author>());
            }
        }

        // GET: Author/Create
        public IActionResult Create()
        {
            return View(new Author { IsActive = true });
        }

        // POST: Author/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("AuthorName,Biography,BirthDate,DeathDate,IsActive")] Author author)
        {
            foreach (var error in _authorService.ValidateInput(author))
            {
                foreach (var field in error.MemberNames)
                    ModelState.AddModelError(field, error.ErrorMessage ?? "Dữ liệu không hợp lệ.");
            }
            if (!ModelState.IsValid)
            {
                return View(author);
            }

            try
            {
                await _authorService.AddAsync(author);
                TempData["SuccessMessage"] = "Thêm tác giả thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(author);
            }
        }

        // GET: Author/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            if (id <= 0) return NotFound();

            var author = await _authorService.GetAsync(id);
            if (author == null) return NotFound();

            return View(author);
        }

        // POST: Author/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("AuthorId,AuthorName,Biography,BirthDate,DeathDate,IsActive")] Author author)
        {
            if (id <= 0 || id != author.AuthorId)
            {
                return BadRequest();
            }

            foreach (var error in _authorService.ValidateInput(author))
            {
                foreach (var field in error.MemberNames)
                    ModelState.AddModelError(field, error.ErrorMessage ?? "Dữ liệu không hợp lệ.");
            }
            if (!ModelState.IsValid)
            {
                return View(author);
            }

            try
            {
                await _authorService.UpdateAsync(author);
                TempData["SuccessMessage"] = "Cập nhật tác giả thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(author);
            }
        }

        // GET: Author/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            if (id <= 0) return NotFound();

            var author = await _authorService.GetAsync(id);
            if (author == null) return NotFound();

            ViewBag.InUse = await _authorService.InUseAsync(id);
            return View(author);
        }

        // POST: Author/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (id <= 0) return BadRequest();
            try
            {
                await _authorService.DeleteAsync(id);
                TempData["SuccessMessage"] = "Xóa tác giả thành công!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
