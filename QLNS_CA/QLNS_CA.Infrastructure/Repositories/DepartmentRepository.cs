using Microsoft.Data.SqlClient;
using QLNS_CA.Application.Interfaces;
using QLNS_CA.Domain.Entities;
using System.Collections.Generic;

namespace QLNS_CA.Infrastructure.Repositories
{
    public class DepartmentRepository : IDepartmentRepository
    {
        private readonly SqlConnectionFactory _factory;

        public DepartmentRepository(SqlConnectionFactory factory)
        {
            _factory = factory;
        }

        public IEnumerable<Department> GetAll()
        {
            var list = new List<Department>();
            using var conn = _factory.CreateConnection();
            using var cmd = new SqlCommand("SELECT DeptId, DeptName FROM Department ORDER BY DeptName", conn);
            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new Department
                {
                    DeptId = reader.GetInt32(0),
                    DeptName = reader.GetString(1)
                });
            }
            return list;
        }

        public Department? GetById(int id)
        {
            using var conn = _factory.CreateConnection();
            using var cmd = new SqlCommand("SELECT DeptId, DeptName FROM Department WHERE DeptId = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            conn.Open();
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return new Department
                {
                    DeptId = reader.GetInt32(0),
                    DeptName = reader.GetString(1)
                };
            }
            return null;
        }

        public void Insert(Department department)
        {
            using var conn = _factory.CreateConnection();
            using var cmd = new SqlCommand("INSERT INTO Department (DeptName) VALUES (@DeptName)", conn);
            cmd.Parameters.AddWithValue("@DeptName", department.DeptName);
            conn.Open();
            cmd.ExecuteNonQuery();
        }

        public void Update(Department department)
        {
            using var conn = _factory.CreateConnection();
            var sql = "UPDATE Department SET DeptName = @DeptName WHERE DeptId = @DeptId";
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@DeptName", department.DeptName);
            cmd.Parameters.AddWithValue("@DeptId", department.DeptId);
            conn.Open();
            cmd.ExecuteNonQuery();
        }

        public void Delete(int id)
        {
            using var conn = _factory.CreateConnection();
            var sql = "DELETE FROM Department WHERE DeptId = @Id";
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Id", id);
            conn.Open();
            cmd.ExecuteNonQuery();
        }
    }
}