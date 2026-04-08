using Dapper;
using SV22T1020279.DataLayers.Interfaces;
using SV22T1020279.Models.Common;
using SV22T1020279.Models.HR;
using Microsoft.Data.SqlClient;

namespace SV22T1020279.DataLayers.SQLServer
{
    /// <summary>
    /// Lớp thực hiện các thao tác truy xuất dữ liệu bảng Employees trong SQL Server
    /// thông qua thư viện Dapper, cài đặt interface IEmployeeRepository
    /// </summary>
    public class EmployeeRepository : IEmployeeRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Khởi tạo repository với chuỗi kết nối đến SQL Server
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối cơ sở dữ liệu</param>
        public EmployeeRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Tạo và trả về đối tượng kết nối đến cơ sở dữ liệu
        /// </summary>
        private SqlConnection GetConnection() => new SqlConnection(_connectionString);

        /// <summary>
        /// Thêm mới một nhân viên vào cơ sở dữ liệu
        /// </summary>
        /// <param name="data">Thông tin nhân viên cần thêm</param>
        /// <returns>Mã EmployeeID vừa được tạo</returns>
        public async Task<int> AddAsync(Employee data)
        {
            using var connection = GetConnection();

            string sql = @"INSERT INTO Employees(FullName, BirthDate, Address, Phone, Email, Photo, IsWorking)
               VALUES(@FullName, @BirthDate, @Address, @Phone, @Email, @Photo, @IsWorking);
               SELECT SCOPE_IDENTITY();";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <summary>
        /// Xóa nhân viên khỏi cơ sở dữ liệu theo mã EmployeeID
        /// </summary>
        /// <param name="id">Mã nhân viên cần xóa</param>
        /// <returns>True nếu xóa thành công, ngược lại False</returns>
        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = GetConnection();
            return await connection.ExecuteAsync("DELETE FROM Employees WHERE EmployeeID=@id", new { id }) > 0;
        }

        /// <summary>
        /// Lấy thông tin một nhân viên theo mã EmployeeID
        /// </summary>
        /// <param name="id">Mã nhân viên cần lấy thông tin</param>
        /// <returns>Đối tượng Employee nếu tìm thấy, ngược lại null</returns>
        public async Task<Employee?> GetAsync(int id)
        {
            using var connection = GetConnection();
            return await connection.QueryFirstOrDefaultAsync<Employee>(
                "SELECT * FROM Employees WHERE EmployeeID=@id", new { id });
        }

        /// <summary>
        /// Cập nhật thông tin nhân viên trong cơ sở dữ liệu
        /// </summary>
        /// <param name="data">Dữ liệu nhân viên cần cập nhật</param>
        /// <returns>True nếu cập nhật thành công, ngược lại False</returns>
        public async Task<bool> UpdateAsync(Employee data)
        {
            using var connection = GetConnection();

            string sql = @"UPDATE Employees
               SET FullName=@FullName,
                   BirthDate=@BirthDate,
                   Address=@Address,
                   Phone=@Phone,
                   Email=@Email,
                   Photo=@Photo,
                   IsWorking=@IsWorking
               WHERE EmployeeID=@EmployeeID";

            return await connection.ExecuteAsync(sql, data) > 0;
        }

        /// <summary>
        /// Kiểm tra địa chỉ email của nhân viên có hợp lệ (không bị trùng) hay không
        /// </summary>
        /// <param name="email">Địa chỉ email cần kiểm tra</param>
        /// <param name="id">
        /// Nếu id = 0: kiểm tra email cho nhân viên mới.
        /// Nếu id khác 0: kiểm tra email cho nhân viên có mã tương ứng (bỏ qua chính bản ghi đó)
        /// </param>
        /// <returns>True nếu email hợp lệ (không trùng), ngược lại False</returns>
        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using var connection = GetConnection();

            int count = await connection.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM Employees WHERE Email=@email AND EmployeeID<>@id",
                new { email, id });

            return count == 0;
        }

        /// <summary>
        /// Kiểm tra nhân viên có đang được tham chiếu trong bảng Orders hay không
        /// </summary>
        /// <param name="id">Mã nhân viên cần kiểm tra</param>
        /// <returns>True nếu nhân viên đang có đơn hàng liên quan</returns>
        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = GetConnection();
            int count = await connection.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM Orders WHERE EmployeeID=@id", new { id });

            return count > 0;
        }

        /// <summary>
        /// Tìm kiếm và lấy danh sách nhân viên dưới dạng phân trang
        /// </summary>
        /// <param name="input">Thông tin tìm kiếm (theo họ tên) và phân trang</param>
        /// <returns>Kết quả phân trang chứa danh sách nhân viên</returns>
        public async Task<PagedResult<Employee>> ListAsync(PaginationSearchInput input)
        {
            using var connection = GetConnection();

            string sqlCount = "SELECT COUNT(*) FROM Employees WHERE FullName LIKE @search";

            string sqlData = @"SELECT *
                               FROM Employees
                               WHERE FullName LIKE @search
                               ORDER BY FullName
                               OFFSET @offset ROWS
                               FETCH NEXT @pagesize ROWS ONLY";

            int count = await connection.ExecuteScalarAsync<int>(sqlCount,
                new { search = $"%{input.SearchValue}%" });

            var data = await connection.QueryAsync<Employee>(sqlData, new
            {
                search = $"%{input.SearchValue}%",
                offset = (input.Page - 1) * input.PageSize,
                pagesize = input.PageSize
            });

            return new PagedResult<Employee>
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = count,
                DataItems = data.ToList()
            };
        }

        /// <summary>
        /// Cập nhật danh sách vai trò (roles) của nhân viên theo địa chỉ email
        /// </summary>
        /// <param name="email">Địa chỉ email của nhân viên</param>
        /// <param name="roles">Chuỗi tên các vai trò, phân cách nhau bằng dấu phẩy</param>
        /// <returns>True nếu cập nhật thành công, ngược lại False</returns>
        public async Task<bool> UpdateRolesAsync(string email, string roles)
        {
            using var connection = GetConnection();

            string sql = @"UPDATE Employees
                   SET RoleNames = @roles
                   WHERE Email = @email";

            return await connection.ExecuteAsync(sql, new { email, roles }) > 0;
        }

        /// <summary>
        /// Đổi mật khẩu của nhân viên theo địa chỉ email
        /// </summary>
        /// <param name="email">Địa chỉ email của nhân viên</param>
        /// <param name="password">Mật khẩu mới đã được mã hóa</param>
        /// <returns>True nếu đổi mật khẩu thành công, ngược lại False</returns>
        public async Task<bool> ChangePasswordAsync(string email, string password)
        {
            using var connection = GetConnection();

            string sql = @"UPDATE Employees
                   SET Password = @password
                   WHERE Email = @email";

            return await connection.ExecuteAsync(sql, new { email, password }) > 0;
        }

        /// <summary>
        /// Xác minh mật khẩu của nhân viên theo địa chỉ email
        /// </summary>
        /// <param name="email">Địa chỉ email của nhân viên</param>
        /// <param name="password">Mật khẩu cần xác minh</param>
        /// <returns>True nếu mật khẩu khớp, ngược lại False</returns>
        public async Task<bool> VerifyPasswordAsync(string email, string password)
        {
            using var connection = GetConnection();

            string sql = @"SELECT COUNT(*)
                   FROM Employees
                   WHERE Email = @email AND Password = @password";

            int count = await connection.ExecuteScalarAsync<int>(sql, new { email, password });

            return count > 0;
        }
    }
}
