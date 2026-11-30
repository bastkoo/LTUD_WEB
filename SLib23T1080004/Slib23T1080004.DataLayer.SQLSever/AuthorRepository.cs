using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Data.SqlClient;
using SLib23T1080004.DataLayer.Interfaces;
using SLib23T1080004.Models.Entities;

namespace SLib23T1080004.DataLayer.SQLServer
{
    public class AuthorRepository : IAuthorRepository
    {
        private readonly DbHelper _dbHelper;

        public AuthorRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public async Task<IEnumerable<Author>> ListAsync()
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = "SELECT AuthorId, AuthorName, Biography, BirthDate, DeathDate, IsActive FROM dbo.Authors";
            return await db.QueryAsync<Author>(sql);
        }

        public async Task<Author?> GetAsync(int id)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = "SELECT AuthorId, AuthorName, Biography, BirthDate, DeathDate, IsActive FROM dbo.Authors WHERE AuthorId = @Id";
            return await db.QueryFirstOrDefaultAsync<Author>(sql, new { Id = id });
        }

        public async Task<int> AddAsync(Author entity)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = @"INSERT INTO dbo.Authors (AuthorName, Biography, BirthDate, DeathDate, IsActive)
                           VALUES (@AuthorName, @Biography, @BirthDate, @DeathDate, @IsActive);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";
            return await db.ExecuteScalarAsync<int>(sql, entity);
        }

        public async Task<bool> UpdateAsync(Author entity)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = @"UPDATE dbo.Authors 
                           SET AuthorName = @AuthorName, Biography = @Biography, 
                               BirthDate = @BirthDate, DeathDate = @DeathDate, IsActive = @IsActive 
                           WHERE AuthorId = @AuthorId";
            int rows = await db.ExecuteAsync(sql, entity);
            return rows > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = "DELETE FROM dbo.Authors WHERE AuthorId = @Id";
            int rows = await db.ExecuteAsync(sql, new { Id = id });
            return rows > 0;
        }

        public async Task<bool> InUsedAsync(int id)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = "SELECT COUNT(1) FROM dbo.BookAuthors WHERE AuthorId = @Id";
            int count = await db.ExecuteScalarAsync<int>(sql, new { Id = id });
            return count > 0;
        }
    }
}