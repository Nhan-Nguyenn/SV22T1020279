using Dapper;
using SV22T1020279.DataLayers.Interfaces;
using SV22T1020279.Models.Common;
using SV22T1020279.Models.Partner;
using Microsoft.Data.SqlClient;
namespace SV22T1020279.DataLayers.SQLServer
{
    /// <summary>
    /// Lớp thực hiện các thao tác truy xuất dữ liệu bảng Customers trong SQL Server
    /// thông qua thư viện Dapper, cài đặt interface ICustomerRepository
    /// </summary>
    public class CustomerRepository : ICustomerRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Khởi tạo repository với chuỗi kết nối đến SQL Server
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối cơ sở dữ liệu</param>
        public CustomerRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Tạo và trả về đối tượng kết nối đến cơ sở dữ liệu
        /// </summary>
        /// <returns>Đối tượng SqlConnection đã được khởi tạo</returns>
        private SqlConnection GetConnection() => new SqlConnection(_connectionString);

        /// <summary>
        /// Thêm mới một khách hàng vào cơ sở dữ liệu
        /// </summary>
        /// <param name="data">Thông tin khách hàng cần thêm</param>
        /// <returns>Mã CustomerID vừa được tạo</returns>
        public async Task<int> AddAsync(Customer data)
        {
            using var connection = GetConnection();

            string sql = @"INSERT INTO Customers(CustomerName, ContactName, Province, Address, Phone, Email, Password, IsLocked)
                           VALUES(@CustomerName,@ContactName,@Province,@Address,@Phone,@Email,@Password,@IsLocked);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <summary>
        /// Xóa khách hàng khỏi cơ sở dữ liệu theo mã CustomerID
        /// </summary>
        /// <param name="id">Mã khách hàng cần xóa</param>
        /// <returns>True nếu xóa thành công, ngược lại False</returns>
        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = GetConnection();

            string sql = "DELETE FROM Customers WHERE CustomerID=@id";

            return await connection.ExecuteAsync(sql, new { id }) > 0;
        }

        /// <summary>
        /// Lấy thông tin một khách hàng theo mã CustomerID
        /// </summary>
        /// <param name="id">Mã khách hàng cần lấy thông tin</param>
        /// <returns>Đối tượng Customer nếu tìm thấy, ngược lại null</returns>
        public async Task<Customer?> GetAsync(int id)
        {
            using var connection = GetConnection();

            string sql = "SELECT * FROM Customers WHERE CustomerID=@id";

            return await connection.QueryFirstOrDefaultAsync<Customer>(sql, new { id });
        }

        /// <summary>
        /// Cập nhật thông tin khách hàng trong cơ sở dữ liệu
        /// </summary>
        /// <param name="data">Dữ liệu khách hàng cần cập nhật</param>
        /// <returns>True nếu cập nhật thành công, ngược lại False</returns>
        public async Task<bool> UpdateAsync(Customer data)
        {
            using var connection = GetConnection();

            string sql = @"UPDATE Customers
                           SET CustomerName=@CustomerName,
                               ContactName=@ContactName,
                               Province=@Province,
                               Address=@Address,
                               Phone=@Phone,
                               Email=@Email,
                               IsLocked=@IsLocked
                           WHERE CustomerID=@CustomerID";

            return await connection.ExecuteAsync(sql, data) > 0;
        }

        /// <summary>
        /// Kiểm tra địa chỉ email của khách hàng có hợp lệ (không bị trùng) hay không
        /// </summary>
        /// <param name="email">Địa chỉ email cần kiểm tra</param>
        /// <param name="id">
        /// Nếu id = 0: kiểm tra email cho khách hàng mới.
        /// Nếu id khác 0: kiểm tra email cho khách hàng có mã tương ứng (bỏ qua chính bản ghi đó)
        /// </param>
        /// <returns>True nếu email hợp lệ (không trùng), ngược lại False</returns>
        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using var connection = GetConnection();

            string sql = @"SELECT COUNT(*)
                           FROM Customers
                           WHERE Email=@email AND CustomerID<>@id";

            int count = await connection.ExecuteScalarAsync<int>(sql, new { email, id });

            return count == 0;
        }

        /// <summary>
        /// Kiểm tra khách hàng có đang được tham chiếu trong bảng Orders hay không
        /// </summary>
        /// <param name="id">Mã khách hàng cần kiểm tra</param>
        /// <returns>True nếu khách hàng đang có đơn hàng liên quan</returns>
        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = GetConnection();

            string sql = "SELECT COUNT(*) FROM Orders WHERE CustomerID=@id";

            int count = await connection.ExecuteScalarAsync<int>(sql, new { id });

            return count > 0;
        }

        /// <summary>
        /// Tìm kiếm và lấy danh sách khách hàng dưới dạng phân trang
        /// </summary>
        /// <param name="input">Thông tin tìm kiếm (theo tên hoặc tên liên hệ) và phân trang</param>
        /// <returns>Kết quả phân trang chứa danh sách khách hàng</returns>
        public async Task<PagedResult<Customer>> ListAsync(PaginationSearchInput input)
        {
            using var connection = GetConnection();

            string search = $"%{input.SearchValue ?? ""}%";

            string sqlCount = @"SELECT COUNT(*)
                                FROM Customers
                                WHERE CustomerName LIKE @search
                                   OR ContactName LIKE @search";

            string sqlData = @"SELECT *
                               FROM Customers
                               WHERE CustomerName LIKE @search
                                  OR ContactName LIKE @search
                               ORDER BY CustomerName
                               OFFSET @offset ROWS
                               FETCH NEXT @pagesize ROWS ONLY";

            int count = await connection.ExecuteScalarAsync<int>(sqlCount, new { search });

            var data = await connection.QueryAsync<Customer>(sqlData, new
            {
                search,
                offset = (input.Page - 1) * input.PageSize,
                pagesize = input.PageSize
            });

            return new PagedResult<Customer>
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = count,
                DataItems = data.ToList()
            };
        }

        /// <summary>
        /// Đổi mật khẩu của khách hàng theo địa chỉ email
        /// </summary>
        /// <param name="email">Địa chỉ email của khách hàng</param>
        /// <param name="password">Mật khẩu mới đã được mã hóa</param>
        /// <returns>True nếu đổi mật khẩu thành công, ngược lại False</returns>
        public async Task<bool> ChangePasswordAsync(string email, string password)
        {
            using var connection = GetConnection();

            string sql = @"UPDATE Customers
                   SET Password = @password
                   WHERE Email = @email";

            return await connection.ExecuteAsync(sql, new { email, password }) > 0;
        }

        /// <summary>
        /// Xác minh mật khẩu của khách hàng theo địa chỉ email
        /// </summary>
        /// <param name="email">Địa chỉ email của khách hàng</param>
        /// <param name="password">Mật khẩu cần xác minh</param>
        /// <returns>True nếu mật khẩu khớp, ngược lại False</returns>
        public async Task<bool> VerifyPasswordAsync(string email, string password)
        {
            using var connection = GetConnection();

            string sql = @"SELECT COUNT(*)
                   FROM Customers
                   WHERE Email = @email AND Password = @password";

            int count = await connection.ExecuteScalarAsync<int>(sql, new { email, password });

            return count > 0;
        }

        /// <summary>
        /// Lấy thông tin khách hàng theo địa chỉ email
        /// </summary>
        /// <param name="email">Địa chỉ email của khách hàng cần tìm</param>
        /// <returns>Đối tượng Customer nếu tìm thấy, ngược lại null</returns>
        public async Task<Customer?> GetByEmailAsync(string email)
        {
            using var connection = GetConnection();
            string sql = "SELECT * FROM Customers WHERE Email = @email";
            return await connection.QueryFirstOrDefaultAsync<Customer>(sql, new { email });
        }
    }
}
