using Microsoft.Data.SqlClient;
using QLNS_CA.Application.Interfaces;
using QLNS_CA.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QLNS_CA.Infrastructure.Repositories
{
    public class EmployeeRepository : IEmployeeRepository
    {
        private readonly SqlConnectionFactory _factory;

        public EmployeeRepository(SqlConnectionFactory factory)
        {
            _factory = factory;
        }

        public List<Employee> GetAll()
        {
            var list = new List<Employee>();
            using var conn = _factory.CreateConnection();
            var sql = "SELECT EmpId, FirstName, LastName, Gender, " +
                      "Birthday, Address, DeptId " +
                      "FROM Employee ORDER BY EmpId";
            using var cmd = new SqlCommand(sql, conn);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read()) list.Add(Map(reader));
            return list;
        }

        public Employee? GetById(int id)
        {
            using var conn = _factory.CreateConnection();
            var sql = "SELECT EmpId, FirstName, LastName, Gender, " +
                      "Birthday, Address, DeptId " +
                      "FROM Employee WHERE EmpId = @Id";
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Id", id);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        }

        public void Insert(Employee employee)
        {
            using var conn = _factory.CreateConnection();
            var sql = @"INSERT INTO Employee
                            (FirstName, LastName, Gender,
                             Birthday, Address, DeptId)
                        VALUES
                            (@FirstName, @LastName, @Gender,
                             @Birthday, @Address, @DeptId)";
            using var cmd = new SqlCommand(sql, conn);
            AddParameters(cmd, employee);

            conn.Open();
            cmd.ExecuteNonQuery();
        }

        public void Update(Employee employee)
        {
            using var conn = _factory.CreateConnection();
            var sql = @"UPDATE Employee SET
                            FirstName = @FirstName,
                            LastName = @LastName,
                            Gender = @Gender,
                            Birthday = @Birthday,
                            Address = @Address,
                            DeptId = @DeptId
                        WHERE EmpId = @EmpId";
            using var cmd = new SqlCommand(sql, conn);
            AddParameters(cmd, employee);
            cmd.Parameters.AddWithValue("@EmpId", employee.EmpId);

            conn.Open();
            cmd.ExecuteNonQuery();
        }

        public void Delete(int id)
        {
            using var conn = _factory.CreateConnection();
            var sql = "DELETE FROM Employee WHERE EmpId = @Id";
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Id", id);

            conn.Open();
            cmd.ExecuteNonQuery();
        }

        private static void AddParameters(SqlCommand cmd, Employee e)
        {
            cmd.Parameters.AddWithValue("@FirstName", e.FirstName);
            cmd.Parameters.AddWithValue("@LastName", e.LastName);
            cmd.Parameters.AddWithValue("@Gender", (object?)e.Gender ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Birthday",
                (object?)e.Birthday ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Address",
                (object?)e.Address ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@DeptId", e.DeptId);
        }

        private static Employee Map(SqlDataReader reader) => new Employee
        {
            EmpId = reader.GetInt32(0),
            FirstName = reader.GetString(1),
            LastName = reader.GetString(2),
            Gender = reader.IsDBNull(3) ? null : reader.GetString(3),
            Birthday = reader.IsDBNull(4) ? null : reader.GetDateTime(4),
            Address = reader.IsDBNull(5) ? null : reader.GetString(5),
            DeptId = reader.GetInt32(6)
        };
    }

}
