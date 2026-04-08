using Dapper;
using SV22T1020279.DataLayers.Interfaces;
using SV22T1020279.Models.Security;
using Microsoft.Data.SqlClient;

namespace SV22T1020279.DataLayers.SQLServer
{
    /// <summary>
    /// Lớp thực hiện xác thực đăng nhập và đổi mật khẩu cho tài khoản khách hàng
    /// trong SQL Server, cài đặt interface IUserAccountRepository
    /// </summary>
    public class CustomerAccountRepository : IUserAccountRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Khởi tạo repository với chuỗi kết nối đến SQL Server
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối cơ sở dữ liệu</param>
        public CustomerAccountRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Tạo và trả về đối tượng kết nối đến cơ sở dữ liệu
        /// </summary>
        private SqlConnection GetConnection() => new SqlConnection(_connectionString);

        /// <summary>
        /// Xác thực đăng nhập của khách hàng. Kiểm tra email, mật khẩu và trạng thái tài khoản không bị khóa.
        /// </summary>
        /// <param name="userName">Địa chỉ email đăng nhập của khách hàng</param>
        /// <param name="password">Mật khẩu đã được mã hóa</param>
        /// <returns>Thông tin tài khoản nếu đăng nhập hợp lệ, ngược lại null</returns>
        public async Task<UserAccount?> Authorize(string userName, string password)
        {
            using var connection = GetConnection();

            string sql = @"SELECT 
                               CustomerID AS UserId,
                               Email AS UserName,
                               CustomerName AS DisplayName,
                               Email,
                               '' AS Photo,
                               'customer' AS RoleNames
                           FROM Customers
                           WHERE Email=@userName 
                                 AND Password=@password 
                                 AND IsLocked=0";

            return await connection.QueryFirstOrDefaultAsync<UserAccount>(
                sql,
                new { userName, password }
            );
        }

        /// <summary>
        /// Đổi mật khẩu của tài khoản khách hàng theo địa chỉ email
        /// </summary>
        /// <param name="userName">Địa chỉ email của khách hàng</param>
        /// <param name="password">Mật khẩu mới đã được mã hóa</param>
        /// <returns>True nếu đổi mật khẩu thành công, ngược lại False</returns>
        public async Task<bool> ChangePasswordAsync(string userName, string password)
        {
            using var connection = GetConnection();

            string sql = @"UPDATE Customers
                           SET Password=@password
                           WHERE Email=@userName";

            return await connection.ExecuteAsync(sql,
                new { userName, password }) > 0;
        }
    }
}