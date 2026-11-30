using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using QLNS_CA.Application.Services;
using QLNS_CA.Domain.Entities;

namespace QLNS_CA.Web.Controllers
{
    public class EmployeeController : Controller
    {
        private readonly IEmployeeService _employeeService;
        private readonly IDepartmentService _departmentService;

        public EmployeeController(IEmployeeService employeeService,
                                   IDepartmentService departmentService)
        {
            _employeeService = employeeService;
            _departmentService = departmentService;
        }

        // GET: Employee/Index
        public IActionResult Index()
        {
            var list = _employeeService.GetAll();
            return View(list);
        }

        // Hàm hỗ trợ tạo SelectList danh sách phòng ban
        private SelectList DepartmentOptions(int? selectedId = null)
        {
            var departments = _departmentService.GetAll();
            return new SelectList(departments, "DeptId", "DeptName", selectedId);
        }

        // GET: Employee/Create
        [HttpGet]
        public IActionResult Create()
        {
            ViewBag.Departments = DepartmentOptions();
            return View();
        }

        // POST: Employee/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Employee employee)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Departments = DepartmentOptions(employee.DeptId);
                return View(employee);
            }

            var (success, error) = _employeeService.Create(employee);
            if (!success)
            {
                ModelState.AddModelError("", error ?? "Có lỗi xảy ra khi thêm nhân viên.");
                ViewBag.Departments = DepartmentOptions(employee.DeptId);
                return View(employee);
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Employee/Edit/5
        [HttpGet]
        public IActionResult Edit(int id)
        {
            var employee = _employeeService.GetById(id);
            if (employee == null) return NotFound();

            ViewBag.Departments = DepartmentOptions(employee.DeptId);
            return View(employee);
        }

        // POST: Employee/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(Employee employee)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Departments = DepartmentOptions(employee.DeptId);
                return View(employee);
            }

            var (success, error) = _employeeService.Update(employee);
            if (!success)
            {
                ModelState.AddModelError("", error ?? "Có lỗi xảy ra khi cập nhật nhân viên.");
                ViewBag.Departments = DepartmentOptions(employee.DeptId);
                return View(employee);
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Employee/Delete/5
        [HttpGet]
        public IActionResult Delete(int id)
        {
            var employee = _employeeService.GetById(id);
            if (employee == null) return NotFound();

            return View(employee);
        }

        // POST: Employee/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int id)
        {
            _employeeService.Delete(id);
            return RedirectToAction(nameof(Index));
        }
    }
}