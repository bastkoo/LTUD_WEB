using System.Collections.Generic;
using System.Threading.Tasks;

namespace SLib23T1080004.DataLayer.Interfaces
{
    /// <summary>
    /// Định nghĩa các hợp đồng (contract) thao tác dữ liệu chung cho các bảng danh mục trong hệ thống.
    /// </summary>
    /// <typeparam name="T">Kiểu Entity tương ứng.</typeparam>
    public interface ICommonRepository<T> where T : class
    {
        /// <summary>
        /// Lấy toàn bộ danh sách dữ liệu.
        /// </summary>
        Task<IEnumerable<T>> ListAsync();

        /// <summary>
        /// Lấy một bản ghi dữ liệu theo mã định danh (ID).
        /// </summary>
        /// <param name="id">Mã định danh bản ghi.</param>
        Task<T?> GetAsync(int id);

        /// <summary>
        /// Thêm mới một bản ghi vào cơ sở dữ liệu.
        /// </summary>
        /// <param name="entity">Đối tượng cần thêm.</param>
        /// <returns>Trả về số dòng bị ảnh hưởng hoặc ID của bản ghi mới.</returns>
        Task<int> AddAsync(T entity);

        /// <summary>
        /// Cập nhật thông tin một bản ghi hiện có.
        /// </summary>
        /// <param name="entity">Đối tượng chứa thông tin cập nhật.</param>
        /// <returns>True nếu cập nhật thành công, ngược lại False.</returns>
        Task<bool> UpdateAsync(T entity);

        /// <summary>
        /// Xóa một bản ghi theo mã định danh.
        /// </summary>
        /// <param name="id">Mã định danh bản ghi cần xóa.</param>
        /// <returns>True nếu xóa thành công, ngược lại False.</returns>
        Task<bool> DeleteAsync(int id);

        /// <summary>
        /// Kiểm tra xem một bản ghi có đang được tham chiếu dữ liệu ở bảng khác hay không.
        /// </summary>
        /// <param name="id">Mã định danh bản ghi cần kiểm tra.</param>
        /// <returns>True nếu đang có dữ liệu tham chiếu, ngược lại False.</returns>
        Task<bool> InUsedAsync(int id);
    }
}