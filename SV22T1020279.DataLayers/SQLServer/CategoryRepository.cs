using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020279.DataLayers.Interfaces;
using SV22T1020279.Models.Common;
using SV22T1020279.Models.Catalog;
using System.Data;

namespace SV22T1020279.DataLayers.SQLServer
{
    /// <summary>
    /// Lớp thực hiện các thao tác truy xuất dữ liệu bảng Categories trong SQL Server
    /// thông qua thư viện Dapper, cài đặt interface IGenericRepository cho entity Category
    /// </summary>
    public class CategoryRepository : IGenericRepository<Category>
    {
        private readonly string _connectionString;

        /// <summary>
        /// Khởi tạo repository với chuỗi kết nối đến SQL Server
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối cơ sở dữ liệu</param>
        public CategoryRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Tạo và trả về đối tượng kết nối đến cơ sở dữ liệu
        /// </summary>
        /// <returns>Đối tượng IDbConnection đã được khởi tạo</returns>
        private IDbConnection GetConnection()
        {
            return new SqlConnection(_connectionString);
        }

        /// <summary>
        /// Truy vấn danh sách loại hàng có hỗ trợ tìm kiếm theo tên và phân trang
        /// </summary>
        /// <param name="input">Thông tin tìm kiếm và phân trang</param>
        /// <returns>Kết quả phân trang chứa danh sách loại hàng</returns>
        public async Task<PagedResult<Category>> ListAsync(PaginationSearchInput input)
        {
            using var connection = GetConnection();

            var result = new PagedResult<Category>()
            {
                Page = input.Page,
                PageSize = input.PageSize
            };

            string search = $"%{input.SearchValue ?? ""}%";

            string countSql = @"
                                SELECT COUNT(*)
                                FROM Categories
                                WHERE CategoryName LIKE @SearchValue";

            result.RowCount = await connection.ExecuteScalarAsync<int>(
                countSql,
                new { SearchValue = search }
            );

            IEnumerable<Category> data;

            if (input.PageSize == 0)
            {
                // Lấy tất cả, không phân trang
                string sqlAll = @"
                    SELECT * FROM Categories
                    WHERE CategoryName LIKE @SearchValue
                    ORDER BY CategoryName";
                data = await connection.QueryAsync<Category>(sqlAll, new { SearchValue = search });
            }
            else
            {
                string sql = @"
                    SELECT * FROM Categories
                    WHERE CategoryName LIKE @SearchValue
                    ORDER BY CategoryName
                    OFFSET @Offset ROWS
                    FETCH NEXT @PageSize ROWS ONLY";
                data = await connection.QueryAsync<Category>(sql, new
                {
                    SearchValue = search,
                    Offset = (input.Page - 1) * input.PageSize,
                    PageSize = input.PageSize
                });
            }

            result.DataItems = data.ToList();

            return result;
        }

        /// <summary>
        /// Lấy thông tin một loại hàng theo mã CategoryID
        /// </summary>
        /// <param name="id">Mã loại hàng cần lấy thông tin</param>
        /// <returns>Đối tượng Category nếu tìm thấy, ngược lại null</returns>
        public async Task<Category?> GetAsync(int id)
        {
            using var connection = GetConnection();

            string sql = @"SELECT * FROM Categories WHERE CategoryID = @CategoryID";

            return await connection.QueryFirstOrDefaultAsync<Category>(sql,
                new { CategoryID = id });
        }

        /// <summary>
        /// Thêm mới một loại hàng vào cơ sở dữ liệu
        /// </summary>
        /// <param name="data">Thông tin loại hàng cần thêm</param>
        /// <returns>Mã CategoryID vừa được tạo</returns>
        public async Task<int> AddAsync(Category data)
        {
            using var connection = GetConnection();

            string sql = @"
                INSERT INTO Categories(CategoryName, Description)
                VALUES(@CategoryName, @Description);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <summary>
        /// Cập nhật thông tin loại hàng trong cơ sở dữ liệu
        /// </summary>
        /// <param name="data">Dữ liệu loại hàng cần cập nhật</param>
        /// <returns>True nếu cập nhật thành công, ngược lại False</returns>
        public async Task<bool> UpdateAsync(Category data)
        {
            using var connection = GetConnection();

            string sql = @"
                UPDATE Categories
                SET CategoryName = @CategoryName,
                    Description = @Description
                WHERE CategoryID = @CategoryID";

            int rows = await connection.ExecuteAsync(sql, data);

            return rows > 0;
        }

        /// <summary>
        /// Xóa loại hàng khỏi cơ sở dữ liệu theo mã CategoryID
        /// </summary>
        /// <param name="id">Mã loại hàng cần xóa</param>
        /// <returns>True nếu xóa thành công, ngược lại False</returns>
        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = GetConnection();

            string sql = @"DELETE FROM Categories WHERE CategoryID = @CategoryID";

            int rows = await connection.ExecuteAsync(sql,
                new { CategoryID = id });

            return rows > 0;
        }

        /// <summary>
        /// Kiểm tra loại hàng có đang được sử dụng trong bảng Products hay không
        /// </summary>
        /// <param name="id">Mã loại hàng cần kiểm tra</param>
        /// <returns>True nếu loại hàng đang được tham chiếu bởi ít nhất một mặt hàng</returns>
        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = GetConnection();

            string sql = @"SELECT COUNT(*) FROM Products WHERE CategoryID = @CategoryID";

            int count = await connection.ExecuteScalarAsync<int>(sql,
                new { CategoryID = id });

            return count > 0;
        }
    }
}
