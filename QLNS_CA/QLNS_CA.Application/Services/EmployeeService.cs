using QLNS_CA.Application.DTOs;
using QLNS_CA.Application.Interfaces;
using QLNS_CA.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QLNS_CA.Application.Services
{
    public class EmployeeService : IEmployeeService
    {
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IDepartmentRepository _departmentRepository;

        public EmployeeService(IEmployeeRepository employeeRepository,
                                IDepartmentRepository departmentRepository)
        {
            _employeeRepository = employeeRepository;
            _departmentRepository = departmentRepository;
        }

        public List<EmployeeListItemDto> GetAll()
        {
            var employees = _employeeRepository.GetAll();
            var allDepartments = _departmentRepository.GetAll();
            var departments = allDepartments
                .ToDictionary(d => d.DeptId, d => d.DeptName);

            return employees.Select(e => new EmployeeListItemDto
            {
                EmpId = e.EmpId,
                FirstName = e.FirstName,
                LastName = e.LastName,
                Gender = e.Gender,
                Birthday = e.Birthday,
                Address = e.Address,
                DeptId = e.DeptId,
                DeptName = departments.TryGetValue(e.DeptId, out var name) ? name : ""
            }).ToList();
        }

        public Employee? GetById(int id) => _employeeRepository.GetById(id);

        public (bool Success, string? Error) Create(Employee employee)
        {
            bool noName = string.IsNullOrWhiteSpace(employee.FirstName)
                       || string.IsNullOrWhiteSpace(employee.LastName);
            if (noName)
                return (false, "Họ và tên không được để trống.");
            if (employee.DeptId <= 0)
                return (false, "Vui lòng chọn phòng ban.");

            _employeeRepository.Insert(employee);
            return (true, null);
        }

        public (bool Success, string? Error) Update(Employee employee)
        {
            bool noName = string.IsNullOrWhiteSpace(employee.FirstName)
                       || string.IsNullOrWhiteSpace(employee.LastName);
            if (noName)
                return (false, "Họ và tên không được để trống.");

            _employeeRepository.Update(employee);
            return (true, null);
        }

        public void Delete(int id) => _employeeRepository.Delete(id);
    }

}
