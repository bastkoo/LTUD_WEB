using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Dapper;
using SLib23T1080004.DataLayer.Interfaces;
using SLib23T1080004.Models.Entities;

namespace SLib23T1080004.DataLayer.SQLServer
{
    public class MemberTypeRepository : IMemberTypeRepository
    {
        private readonly DbHelper _dbHelper;

        public MemberTypeRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public async Task<IEnumerable<MemberType>> ListAsync()
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = "SELECT MemberTypeId, TypeName, MaxActiveLoans, LoanPeriodDays, MaxRenewals, IsActive FROM dbo.MemberTypes";
            return await db.QueryAsync<MemberType>(sql);
        }

        public async Task<MemberType?> GetAsync(int id)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = "SELECT MemberTypeId, TypeName, MaxActiveLoans, LoanPeriodDays, MaxRenewals, IsActive FROM dbo.MemberTypes WHERE MemberTypeId = @Id";
            return await db.QueryFirstOrDefaultAsync<MemberType>(sql, new { Id = id });
        }

        public async Task<int> AddAsync(MemberType entity)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = @"INSERT INTO dbo.MemberTypes (TypeName, MaxActiveLoans, LoanPeriodDays, MaxRenewals, IsActive)
                           VALUES (@TypeName, @MaxActiveLoans, @LoanPeriodDays, @MaxRenewals, @IsActive);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";
            return await db.ExecuteScalarAsync<int>(sql, entity);
        }

        public async Task<bool> UpdateAsync(MemberType entity)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = @"UPDATE dbo.MemberTypes 
                           SET TypeName = @TypeName, MaxActiveLoans = @MaxActiveLoans, 
                               LoanPeriodDays = @LoanPeriodDays, MaxRenewals = @MaxRenewals, IsActive = @IsActive 
                           WHERE MemberTypeId = @MemberTypeId";
            int rows = await db.ExecuteAsync(sql, entity);
            return rows > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = "DELETE FROM dbo.MemberTypes WHERE MemberTypeId = @Id";
            int rows = await db.ExecuteAsync(sql, new { Id = id });
            return rows > 0;
        }

        public async Task<bool> InUsedAsync(int id)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = "SELECT COUNT(1) FROM dbo.Members WHERE MemberTypeId = @Id";
            int count = await db.ExecuteScalarAsync<int>(sql, new { Id = id });
            return count > 0;
        }

    }
}
