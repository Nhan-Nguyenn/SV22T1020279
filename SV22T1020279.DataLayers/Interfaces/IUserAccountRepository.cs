using SV22T1020279.Models.Security;

namespace SV22T1020279.DataLayers.Interfaces
{
    /// <summary>
    /// Định nghĩa các phép xử lý dữ liệu liên quan đến tài khoản người dùng
    /// </summary>
    public interface IUserAccountRepository
    {
        /// <summary>
        /// Xác thực thông tin đăng nhập của người dùng
        /// </summary>
        /// <param name="userName">Tên đăng nhập (thường là địa chỉ email)</param>
        /// <param name="password">Mật khẩu đã được mã hóa</param>
        /// <returns>
        /// Thông tin tài khoản người dùng nếu đăng nhập hợp lệ,
        /// ngược lại trả về null
        /// </returns>
        Task<UserAccount?> Authorize(string userName, string password);

        /// <summary>
        /// Đổi mật khẩu của tài khoản người dùng
        /// </summary>
        /// <param name="userName">Tên đăng nhập (thường là địa chỉ email)</param>
        /// <param name="password">Mật khẩu mới đã được mã hóa</param>
        /// <returns>True nếu đổi mật khẩu thành công, ngược lại False</returns>
        Task<bool> ChangePasswordAsync(string userName, string password);
    }
}
