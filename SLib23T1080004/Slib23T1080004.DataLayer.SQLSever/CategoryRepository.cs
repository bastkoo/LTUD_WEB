using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Dapper;
using SLib23T1080004.DataLayer.Interfaces;
using SLib23T1080004.Models.Entities;

namespace SLib23T1080004.DataLayer.SQLServer
{
    public class CategoryRepository : ICategoryRepository
    {
        private readonly DbHelper _dbHelper;

        public CategoryRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public async Task<IEnumerable<Category>> ListAsync()
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = "SELECT CategoryId, CategoryName, ParentCategoryId, Description, IsActive FROM dbo.Categories";
            return await db.QueryAsync<Category>(sql);
        }

        public async Task<Category?> GetAsync(int id)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = "SELECT CategoryId, CategoryName, ParentCategoryId, Description, IsActive FROM dbo.Categories WHERE CategoryId = @Id";
            return await db.QueryFirstOrDefaultAsync<Category>(sql, new { Id = id });
        }

        public async Task<int> AddAsync(Category entity)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = @"INSERT INTO dbo.Categories (CategoryName, ParentCategoryId, Description, IsActive)
                           VALUES (@CategoryName, @ParentCategoryId, @Description, @IsActive);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";
            return await db.ExecuteScalarAsync<int>(sql, entity);
        }

        public async Task<bool> UpdateAsync(Category entity)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = @"UPDATE dbo.Categories 
                           SET CategoryName = @CategoryName, ParentCategoryId = @ParentCategoryId, 
                               Description = @Description, IsActive = @IsActive 
                           WHERE CategoryId = @CategoryId";
            int rows = await db.ExecuteAsync(sql, entity);
            return rows > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = "DELETE FROM dbo.Categories WHERE CategoryId = @Id";
            int rows = await db.ExecuteAsync(sql, new { Id = id });
            return rows > 0;
        }

        public async Task<bool> InUsedAsync(int id)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            // Kiểm tra xem thể loại có đang làm thể loại cha của thể loại khác HOẶC đang gắn với sách nào không
            string sql = @"SELECT 
                           (
                               (SELECT COUNT(1) FROM dbo.Categories WHERE ParentCategoryId = @Id) + 
                               (SELECT COUNT(1) FROM dbo.BookCategories WHERE CategoryId = @Id)
                           )";
            int count = await db.ExecuteScalarAsync<int>(sql, new { Id = id });
            return count > 0;
        }
    }
}