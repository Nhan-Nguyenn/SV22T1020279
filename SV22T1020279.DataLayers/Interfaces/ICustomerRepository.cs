using SV22T1020279.Models.Partner;

namespace SV22T1020279.DataLayers.Interfaces
{
    /// <summary>
    /// Định nghĩa các phép xử lý dữ liệu liên quan đến khách hàng,
    /// kế thừa các thao tác CRUD cơ bản từ IGenericRepository
    /// </summary>
    public interface ICustomerRepository : IGenericRepository<Customer>
    {
        /// <summary>
        /// Kiểm tra xem địa chỉ email có hợp lệ (không bị trùng) hay không
        /// </summary>
        /// <param name="email">Địa chỉ email cần kiểm tra</param>
        /// <param name="id">
        /// Nếu id = 0: kiểm tra email cho khách hàng mới.
        /// Nếu id khác 0: kiểm tra email cho khách hàng có mã tương ứng (bỏ qua chính bản ghi đó)
        /// </param>
        /// <returns>True nếu email hợp lệ (không trùng), ngược lại False</returns>
        Task<bool> ValidateEmailAsync(string email, int id = 0);

        /// <summary>
        /// Đổi mật khẩu của khách hàng theo địa chỉ email
        /// </summary>
        /// <param name="email">Địa chỉ email của khách hàng</param>
        /// <param name="password">Mật khẩu mới (đã được mã hóa)</param>
        /// <returns>True nếu đổi mật khẩu thành công, ngược lại False</returns>
        Task<bool> ChangePasswordAsync(string email, string password);

        /// <summary>
        /// Xác minh mật khẩu của khách hàng
        /// </summary>
        /// <param name="email">Địa chỉ email của khách hàng</param>
        /// <param name="password">Mật khẩu cần xác minh</param>
        /// <returns>True nếu mật khẩu khớp, ngược lại False</returns>
        Task<bool> VerifyPasswordAsync(string email, string password);

        /// <summary>
        /// Lấy thông tin khách hàng theo địa chỉ email
        /// </summary>
        /// <param name="email">Địa chỉ email của khách hàng</param>
        /// <returns>Đối tượng Customer nếu tìm thấy, ngược lại null</returns>
        Task<Customer?> GetByEmailAsync(string email);
    }
}
