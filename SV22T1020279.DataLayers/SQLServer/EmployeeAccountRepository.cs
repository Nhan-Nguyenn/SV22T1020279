using Dapper;
using SV22T1020279.DataLayers.Interfaces;
using SV22T1020279.Models.Security;
using Microsoft.Data.SqlClient;
namespace SV22T1020279.DataLayers.SQLServer
{
    /// <summary>
    /// Lớp thực hiện xác thực đăng nhập và đổi mật khẩu cho tài khoản nhân viên
    /// trong SQL Server, cài đặt interface IUserAccountRepository
    /// </summary>
    public class EmployeeAccountRepository : IUserAccountRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Khởi tạo repository với chuỗi kết nối đến SQL Server
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối cơ sở dữ liệu</param>
        public EmployeeAccountRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Tạo và trả về đối tượng kết nối đến cơ sở dữ liệu
        /// </summary>
        private SqlConnection GetConnection() => new SqlConnection(_connectionString);

        /// <summary>
        /// Xác thực đăng nhập của nhân viên. Kiểm tra email, mật khẩu và trạng thái đang làm việc.
        /// Trả về thông tin tài khoản kèm danh sách vai trò (RoleNames) để phân quyền.
        /// </summary>
        /// <param name="userName">Địa chỉ email đăng nhập của nhân viên</param>
        /// <param name="password">Mật khẩu đã được mã hóa</param>
        /// <returns>Thông tin tài khoản nếu đăng nhập hợp lệ, ngược lại null</returns>
        public async Task<UserAccount?> Authorize(string userName, string password)
        {
            using var connection = GetConnection();

            string sql = @"SELECT 
                               EmployeeID AS UserId,
                               Email AS UserName,
                               FullName AS DisplayName,
                               Email,
                               Photo,
                               RoleNames
                           FROM Employees
                           WHERE Email=@userName
                                 AND Password=@password
                                 AND IsWorking=1";

            return await connection.QueryFirstOrDefaultAsync<UserAccount>(
                sql,
                new { userName, password }
            );
        }

        /// <summary>
        /// Đổi mật khẩu của tài khoản nhân viên theo địa chỉ email
        /// </summary>
        /// <param name="userName">Địa chỉ email của nhân viên</param>
        /// <param name="password">Mật khẩu mới đã được mã hóa</param>
        /// <returns>True nếu đổi mật khẩu thành công, ngược lại False</returns>
        public async Task<bool> ChangePasswordAsync(string userName, string password)
        {
            using var connection = GetConnection();

            string sql = @"UPDATE Employees
                           SET Password=@password
                           WHERE Email=@userName";

            return await connection.ExecuteAsync(sql,
                new { userName, password }) > 0;
        }
    }
}