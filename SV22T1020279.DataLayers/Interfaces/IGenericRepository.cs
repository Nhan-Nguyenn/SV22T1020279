using SV22T1020279.Models.Common;

namespace SV22T1020279.DataLayers.Interfaces
{
    /// <summary>
    /// Định nghĩa các phép xử lý dữ liệu cơ bản (CRUD) trên một kiểu dữ liệu T
    /// (T là một Entity hoặc DomainModel bất kỳ)
    /// </summary>
    /// <typeparam name="T">Kiểu dữ liệu của entity cần thao tác</typeparam>
    public interface IGenericRepository<T> where T : class
    {
        /// <summary>
        /// Truy vấn, tìm kiếm dữ liệu và trả về kết quả dưới dạng phân trang
        /// </summary>
        /// <param name="input">Thông tin tìm kiếm và phân trang</param>
        /// <returns>Kết quả phân trang chứa danh sách bản ghi kiểu T</returns>
        Task<PagedResult<T>> ListAsync(PaginationSearchInput input);

        /// <summary>
        /// Lấy thông tin một bản ghi theo mã định danh
        /// </summary>
        /// <param name="id">Mã định danh của bản ghi cần lấy</param>
        /// <returns>Đối tượng kiểu T nếu tìm thấy, ngược lại trả về null</returns>
        Task<T?> GetAsync(int id);

        /// <summary>
        /// Bổ sung một bản ghi mới vào cơ sở dữ liệu
        /// </summary>
        /// <param name="data">Dữ liệu của bản ghi cần thêm mới</param>
        /// <returns>Mã định danh (thường là IDENTITY) của bản ghi vừa được thêm</returns>
        Task<int> AddAsync(T data);

        /// <summary>
        /// Cập nhật thông tin một bản ghi trong cơ sở dữ liệu
        /// </summary>
        /// <param name="data">Dữ liệu cần cập nhật</param>
        /// <returns>True nếu cập nhật thành công, ngược lại False</returns>
        Task<bool> UpdateAsync(T data);

        /// <summary>
        /// Xóa một bản ghi khỏi cơ sở dữ liệu theo mã định danh
        /// </summary>
        /// <param name="id">Mã định danh của bản ghi cần xóa</param>
        /// <returns>True nếu xóa thành công, ngược lại False</returns>
        Task<bool> DeleteAsync(int id);

        /// <summary>
        /// Kiểm tra xem một bản ghi có đang được tham chiếu bởi dữ liệu khác hay không
        /// </summary>
        /// <param name="id">Mã định danh của bản ghi cần kiểm tra</param>
        /// <returns>True nếu bản ghi đang được sử dụng, ngược lại False</returns>
        Task<bool> IsUsedAsync(int id);
    }
}
