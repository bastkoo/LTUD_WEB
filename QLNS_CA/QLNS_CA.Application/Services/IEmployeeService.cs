using QLNS_CA.Application.DTOs;
using QLNS_CA.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QLNS_CA.Application.Services
{
    public interface IEmployeeService
    {
        List<EmployeeListItemDto> GetAll();
        Employee? GetById(int id);
        (bool Success, string? Error) Create(Employee employee);
        (bool Success, string? Error) Update(Employee employee);
        void Delete(int id);
    }

}
