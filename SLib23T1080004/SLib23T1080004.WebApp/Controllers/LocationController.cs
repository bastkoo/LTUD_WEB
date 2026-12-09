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

    public class LocationController : Controller
    {
        private readonly LocationService _locationService;

        public LocationController(LocationService locationService)
        {
            _locationService = locationService;
        }

        // GET: Location
        public async Task<IActionResult> Index()
        {
            try
            {
                var locations = await _locationService.ListAsync();
                return View(locations);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Không thể tải danh sách vị trí: " + ex.Message;
                return View(new List<Location>());
            }
        }

        // GET: Location/Create
        public IActionResult Create()
        {
            return View(new Location { IsActive = true });
        }

        // POST: Location/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("LocationCode,LocationName,Floor,Room,Shelf,Description,IsActive")] Location location)
        {
            foreach (var error in _locationService.ValidateInput(location))
            {
                foreach (var field in error.MemberNames)
                    ModelState.AddModelError(field, error.ErrorMessage ?? "Dữ liệu không hợp lệ.");
            }
            if (!ModelState.IsValid)
            {
                return View(location);
            }

            try
            {
                await _locationService.AddAsync(location);
                TempData["SuccessMessage"] = "Thêm vị trí lưu trữ thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(location);
            }
        }

        // GET: Location/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            if (id <= 0) return NotFound();

            var location = await _locationService.GetAsync(id);
            if (location == null) return NotFound();

            return View(location);
        }

        // POST: Location/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("LocationId,LocationCode,LocationName,Floor,Room,Shelf,Description,IsActive")] Location location)
        {
            if (id <= 0 || id != location.LocationId) return BadRequest();

            foreach (var error in _locationService.ValidateInput(location))
            {
                foreach (var field in error.MemberNames)
                    ModelState.AddModelError(field, error.ErrorMessage ?? "Dữ liệu không hợp lệ.");
            }
            if (!ModelState.IsValid)
            {
                return View(location);
            }

            try
            {
                await _locationService.UpdateAsync(location);
                TempData["SuccessMessage"] = "Cập nhật vị trí lưu trữ thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(location);
            }
        }

        // GET: Location/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            if (id <= 0) return NotFound();

            var location = await _locationService.GetAsync(id);
            if (location == null) return NotFound();

            ViewBag.InUse = await _locationService.InUseAsync(id);
            return View(location);
        }

        // POST: Location/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (id <= 0) return BadRequest();
            try
            {
                await _locationService.DeleteAsync(id);
                TempData["SuccessMessage"] = "Xóa vị trí lưu trữ thành công!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
