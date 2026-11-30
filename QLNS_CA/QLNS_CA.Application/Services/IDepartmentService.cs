using QLNS_CA.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QLNS_CA.Application.Services
{
    public interface IDepartmentService
    {
        List<Department> GetAll();
        Department? GetById(int id);
        (bool Success, string? Error) Create(Department department);
        (bool Success, string? Error) Update(Department department);
        void Delete(int id);
    }

}