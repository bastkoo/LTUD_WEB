using QLNS_CA.Application.Interfaces;
using QLNS_CA.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq; // Cần thiết để sử dụng .ToList()

namespace QLNS_CA.Application.Services
{
    public class DepartmentService : IDepartmentService
    {
        private readonly IDepartmentRepository _departmentRepository;

        public DepartmentService(IDepartmentRepository departmentRepository)
        {
            _departmentRepository = departmentRepository;
        }

        // Thêm .ToList() để chuyển từ IEnumerable<Department> sang List<Department>
        public List<Department> GetAll() => _departmentRepository.GetAll().ToList();

        public Department? GetById(int id) => _departmentRepository.GetById(id);

        public (bool Success, string? Error) Create(Department department)
        {
            if (string.IsNullOrWhiteSpace(department.DeptName))
                return (false, "Tên phòng ban không được để trống.");

            _departmentRepository.Insert(department);
            return (true, null);
        }

        public (bool Success, string? Error) Update(Department department)
        {
            if (string.IsNullOrWhiteSpace(department.DeptName))
                return (false, "Tên phòng ban không được để trống.");

            _departmentRepository.Update(department);
            return (true, null);
        }

        public void Delete(int id) => _departmentRepository.Delete(id);
    }
}