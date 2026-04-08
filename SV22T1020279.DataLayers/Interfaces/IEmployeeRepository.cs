using SV22T1020279.Models.HR;
using SV22T1020279.Models.Security;

namespace SV22T1020279.DataLayers.Interfaces
{
    /// <summary>
    /// Định nghĩa các phép xử lý dữ liệu liên quan đến nhân viên,
    /// kế thừa các thao tác CRUD cơ bản từ IGenericRepository
    /// </summary>
    public interface IEmployeeRepository : IGenericRepository<Employee>
    {
        /// <summary>
        /// Kiểm tra xem địa chỉ email của nhân viên có hợp lệ (không bị trùng) hay không
        /// </summary>
        /// <param name="email">Địa chỉ email cần kiểm tra</param>
        /// <param name="employeeID">
        /// Nếu employeeID = 0: kiểm tra email cho nhân viên mới.
        /// Nếu employeeID khác 0: kiểm tra email cho nhân viên có mã tương ứng (bỏ qua chính bản ghi đó)
        /// </param>
        /// <returns>True nếu email hợp lệ (không trùng), ngược lại False</returns>
        Task<bool> ValidateEmailAsync(string email, int employeeID);

        /// <summary>
        /// Cập nhật danh sách vai trò (roles) của nhân viên theo địa chỉ email
        /// </summary>
        /// <param name="email">Địa chỉ email của nhân viên</param>
        /// <param name="roles">Chuỗi tên các vai trò, phân cách nhau bằng dấu phẩy</param>
        /// <returns>True nếu cập nhật thành công, ngược lại False</returns>
        Task<bool> UpdateRolesAsync(string email, string roles);

        /// <summary>
        /// Đổi mật khẩu của nhân viên theo địa chỉ email
        /// </summary>
        /// <param name="email">Địa chỉ email của nhân viên</param>
        /// <param name="password">Mật khẩu mới (đã được mã hóa)</param>
        /// <returns>True nếu đổi mật khẩu thành công, ngược lại False</returns>
        Task<bool> ChangePasswordAsync(string email, string password);

        /// <summary>
        /// Xác minh mật khẩu của nhân viên
        /// </summary>
        /// <param name="email">Địa chỉ email của nhân viên</param>
        /// <param name="password">Mật khẩu cần xác minh</param>
        /// <returns>True nếu mật khẩu khớp, ngược lại False</returns>
        Task<bool> VerifyPasswordAsync(string email, string password);
    }
}
