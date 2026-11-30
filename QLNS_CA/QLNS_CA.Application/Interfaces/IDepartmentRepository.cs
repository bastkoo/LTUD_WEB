using QLNS_CA.Domain.Entities;
using System.Collections.Generic;

namespace QLNS_CA.Application.Interfaces
{
    public interface IDepartmentRepository
    {
        IEnumerable<Department> GetAll();
        Department? GetById(int id);
        void Insert(Department department);
        void Update(Department department);
        void Delete(int id);
    }
}