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
    public class PublisherController : Controller
    {
        private readonly PublisherService _publisherService;

        public PublisherController(PublisherService publisherService)
        {
            _publisherService = publisherService;
        }

        // GET: Publisher
        public async Task<IActionResult> Index()
        {
            try
            {
                var publishers = await _publisherService.ListAsync();
                return View(publishers);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Không thể tải danh sách nhà xuất bản: " + ex.Message;
                return View(new List<Publisher>());
            }
        }

        // GET: Publisher/Create
        public IActionResult Create()
        {
            return View(new Publisher { IsActive = true, CreatedAt = DateTime.Now });
        }

        // POST: Publisher/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("PublisherName,Address,Phone,Email,Website,IsActive")] Publisher publisher)
        {
            foreach (var error in _publisherService.ValidateInput(publisher))
            {
                foreach (var field in error.MemberNames)
                    ModelState.AddModelError(field, error.ErrorMessage ?? "Dữ liệu không hợp lệ.");
            }
            if (!ModelState.IsValid)
            {
                return View(publisher);
            }

            try
            {
                publisher.CreatedAt = DateTime.Now;
                await _publisherService.AddAsync(publisher);
                TempData["SuccessMessage"] = "Thêm nhà xuất bản thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(publisher);
            }
        }

        // GET: Publisher/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            if (id <= 0) return NotFound();

            var publisher = await _publisherService.GetAsync(id);
            if (publisher == null) return NotFound();

            return View(publisher);
        }

        // POST: Publisher/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("PublisherId,PublisherName,Address,Phone,Email,Website,IsActive")] Publisher publisher)
        {
            if (id <= 0 || id != publisher.PublisherId) return BadRequest();

            foreach (var error in _publisherService.ValidateInput(publisher))
            {
                foreach (var field in error.MemberNames)
                    ModelState.AddModelError(field, error.ErrorMessage ?? "Dữ liệu không hợp lệ.");
            }
            if (!ModelState.IsValid)
            {
                return View(publisher);
            }

            try
            {
                await _publisherService.UpdateAsync(publisher);
                TempData["SuccessMessage"] = "Cập nhật nhà xuất bản thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(publisher);
            }
        }

        // GET: Publisher/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            if (id <= 0) return NotFound();

            var publisher = await _publisherService.GetAsync(id);
            if (publisher == null) return NotFound();

            ViewBag.InUse = await _publisherService.InUseAsync(id);
            return View(publisher);
        }

        // POST: Publisher/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (id <= 0) return BadRequest();
            try
            {
                await _publisherService.DeleteAsync(id);
                TempData["SuccessMessage"] = "Xóa nhà xuất bản thành công!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
