using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Dapper;
using SLib23T1080004.DataLayer.Interfaces;
using SLib23T1080004.Models.Entities;

namespace SLib23T1080004.DataLayer.SQLServer
{
    public class PublisherRepository : IPublisherRepository
    {
        private readonly DbHelper _dbHelper;

        public PublisherRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public async Task<IEnumerable<Publisher>> ListAsync()
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = "SELECT PublisherId, PublisherName, Address, Phone, Email, Website, IsActive, CreatedAt FROM dbo.Publishers";
            return await db.QueryAsync<Publisher>(sql);
        }

        public async Task<Publisher?> GetAsync(int id)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = "SELECT PublisherId, PublisherName, Address, Phone, Email, Website, IsActive, CreatedAt FROM dbo.Publishers WHERE PublisherId = @Id";
            return await db.QueryFirstOrDefaultAsync<Publisher>(sql, new { Id = id });
        }

        public async Task<int> AddAsync(Publisher entity)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = @"INSERT INTO dbo.Publishers (PublisherName, Address, Phone, Email, Website, IsActive)
                           VALUES (@PublisherName, @Address, @Phone, @Email, @Website, @IsActive);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";
            return await db.ExecuteScalarAsync<int>(sql, entity);
        }

        public async Task<bool> UpdateAsync(Publisher entity)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = @"UPDATE dbo.Publishers 
                           SET PublisherName = @PublisherName, Address = @Address, Phone = @Phone, 
                               Email = @Email, Website = @Website, IsActive = @IsActive 
                           WHERE PublisherId = @PublisherId";
            int rows = await db.ExecuteAsync(sql, entity);
            return rows > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = "DELETE FROM dbo.Publishers WHERE PublisherId = @Id";
            int rows = await db.ExecuteAsync(sql, new { Id = id });
            return rows > 0;
        }

        public async Task<bool> InUsedAsync(int id)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = "SELECT COUNT(1) FROM dbo.Books WHERE PublisherId = @Id";
            int count = await db.ExecuteScalarAsync<int>(sql, new { Id = id });
            return count > 0;
        }
    }
}