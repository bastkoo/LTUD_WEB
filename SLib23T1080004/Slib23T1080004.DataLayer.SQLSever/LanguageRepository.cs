using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Dapper;
using SLib23T1080004.DataLayer.Interfaces;
using SLib23T1080004.Models.Entities;

namespace SLib23T1080004.DataLayer.SQLServer
{
    public class LanguageRepository : ILanguageRepository
    {
        private readonly DbHelper _dbHelper;

        public LanguageRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public async Task<IEnumerable<Language>> ListAsync()
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = "SELECT LanguageId, LanguageCode, LanguageName, IsActive FROM dbo.Languages";
            return await db.QueryAsync<Language>(sql);
        }

        public async Task<Language?> GetAsync(int id)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = "SELECT LanguageId, LanguageCode, LanguageName, IsActive FROM dbo.Languages WHERE LanguageId = @Id";
            return await db.QueryFirstOrDefaultAsync<Language>(sql, new { Id = id });
        }

        public async Task<int> AddAsync(Language entity)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = @"INSERT INTO dbo.Languages (LanguageCode, LanguageName, IsActive)
                           VALUES (@LanguageCode, @LanguageName, @IsActive);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";
            return await db.ExecuteScalarAsync<int>(sql, entity);
        }

        public async Task<bool> UpdateAsync(Language entity)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = @"UPDATE dbo.Languages 
                           SET LanguageCode = @LanguageCode, LanguageName = @LanguageName, IsActive = @IsActive 
                           WHERE LanguageId = @LanguageId";
            int rows = await db.ExecuteAsync(sql, entity);
            return rows > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = "DELETE FROM dbo.Languages WHERE LanguageId = @Id";
            int rows = await db.ExecuteAsync(sql, new { Id = id });
            return rows > 0;
        }

        public async Task<bool> InUsedAsync(int id)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = "SELECT COUNT(1) FROM dbo.Books WHERE LanguageId = @Id";
            int count = await db.ExecuteScalarAsync<int>(sql, new { Id = id });
            return count > 0;
        }

    }
}
