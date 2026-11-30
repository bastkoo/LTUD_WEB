using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;
namespace SLib23T1080004.DataLayer.SQLServer
{
    /// <summary>
    /// Lớp hỗ trợ khởi tạo kết nối đến cơ sở dữ liệu SQL Server sử dụng Dapper.
    /// </summary>
    public class DbHelper
    {
        private readonly string _connectionString;

        /// <summary>
        /// Khởi tạo DbHelper bằng cách đọc chuỗi kết nối từ cấu hình hệ thống.
        /// </summary>
        /// <param name="configuration">Cấu hình ứng dụng (IConfiguration).</param>
        public DbHelper(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("LibraryManagementDB")!;
        }

        /// <summary>
        /// Tạo và trả về một đối tượng SqlConnection mới.
        /// </summary>
        /// <returns>SqlConnection chưa mở kết nối.</returns>
        public SqlConnection GetConnection() => new SqlConnection(_connectionString);
    }
}