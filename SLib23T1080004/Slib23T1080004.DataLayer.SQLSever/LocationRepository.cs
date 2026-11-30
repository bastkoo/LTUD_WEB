using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Dapper;
using SLib23T1080004.DataLayer.Interfaces;
using SLib23T1080004.Models.Entities;

namespace SLib23T1080004.DataLayer.SQLServer
{
    public class LocationRepository : ILocationRepository
    {
        private readonly DbHelper _dbHelper;

        public LocationRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public async Task<IEnumerable<Location>> ListAsync()
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = "SELECT LocationId, LocationCode, LocationName, Floor, Room, Shelf, Description, IsActive FROM dbo.Locations";
            return await db.QueryAsync<Location>(sql);
        }

        public async Task<Location?> GetAsync(int id)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = "SELECT LocationId, LocationCode, LocationName, Floor, Room, Shelf, Description, IsActive FROM dbo.Locations WHERE LocationId = @Id";
            return await db.QueryFirstOrDefaultAsync<Location>(sql, new { Id = id });
        }

        public async Task<int> AddAsync(Location entity)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = @"INSERT INTO dbo.Locations (LocationCode, LocationName, Floor, Room, Shelf, Description, IsActive)
                           VALUES (@LocationCode, @LocationName, @Floor, @Room, @Shelf, @Description, @IsActive);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";
            return await db.ExecuteScalarAsync<int>(sql, entity);
        }

        public async Task<bool> UpdateAsync(Location entity)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = @"UPDATE dbo.Locations 
                           SET LocationCode = @LocationCode, LocationName = @LocationName, Floor = @Floor, 
                               Room = @Room, Shelf = @Shelf, Description = @Description, IsActive = @IsActive 
                           WHERE LocationId = @LocationId";
            int rows = await db.ExecuteAsync(sql, entity);
            return rows > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = "DELETE FROM dbo.Locations WHERE LocationId = @Id";
            int rows = await db.ExecuteAsync(sql, new { Id = id });
            return rows > 0;
        }

        public async Task<bool> InUsedAsync(int id)
        {
            using IDbConnection db = _dbHelper.GetConnection();
            string sql = "SELECT COUNT(1) FROM dbo.BookCopies WHERE LocationId = @Id";
            int count = await db.ExecuteScalarAsync<int>(sql, new { Id = id });
            return count > 0;
        }
    }
}