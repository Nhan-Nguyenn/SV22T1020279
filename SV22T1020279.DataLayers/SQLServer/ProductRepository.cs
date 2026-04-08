using Dapper;
using SV22T1020279.DataLayers.Interfaces;
using SV22T1020279.Models.Catalog;
using SV22T1020279.Models.Common;
using Microsoft.Data.SqlClient;
namespace SV22T1020279.DataLayers.SQLServer
{
    /// <summary>
    /// Lớp thực hiện các thao tác truy xuất dữ liệu liên quan đến mặt hàng trong SQL Server
    /// thông qua thư viện Dapper, cài đặt interface IProductRepository.
    /// Bao gồm thao tác trên mặt hàng, thuộc tính (ProductAttribute) và ảnh (ProductPhoto).
    /// </summary>
    public class ProductRepository : IProductRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Khởi tạo repository với chuỗi kết nối đến SQL Server
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối cơ sở dữ liệu</param>
        public ProductRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Tạo và trả về đối tượng kết nối đến cơ sở dữ liệu
        /// </summary>
        private SqlConnection GetConnection() => new SqlConnection(_connectionString);

        /// <summary>
        /// Thêm mới một mặt hàng vào cơ sở dữ liệu
        /// </summary>
        /// <param name="data">Thông tin mặt hàng cần thêm</param>
        /// <returns>Mã ProductID vừa được tạo</returns>
        public async Task<int> AddAsync(Product data)
        {
            using var connection = GetConnection();

            string sql = @"INSERT INTO Products(ProductName, Unit, Price, Photo, CategoryID, SupplierID, ProductDescription, IsSelling)
                   VALUES(@ProductName, @Unit, @Price, @Photo, @CategoryID, @SupplierID, @ProductDescription, @IsSelling);
                   SELECT CAST(SCOPE_IDENTITY() AS INT);";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <summary>
        /// Xóa mặt hàng khỏi cơ sở dữ liệu theo mã ProductID
        /// </summary>
        /// <param name="productID">Mã mặt hàng cần xóa</param>
        /// <returns>True nếu xóa thành công, ngược lại False</returns>
        public async Task<bool> DeleteAsync(int productID)
        {
            using var connection = GetConnection();
            // Xóa ảnh và thuộc tính liên quan trước để tránh FK constraint
            await connection.ExecuteAsync("DELETE FROM ProductPhotos WHERE ProductID=@productID", new { productID });
            await connection.ExecuteAsync("DELETE FROM ProductAttributes WHERE ProductID=@productID", new { productID });
            string sql = "DELETE FROM Products WHERE ProductID=@productID";
            return await connection.ExecuteAsync(sql, new { productID }) > 0;
        }

        /// <summary>
        /// Lấy thông tin chi tiết của một mặt hàng, kèm tên loại hàng và tên nhà cung cấp thông qua JOIN
        /// </summary>
        /// <param name="productID">Mã mặt hàng cần lấy thông tin</param>
        /// <returns>Đối tượng Product nếu tìm thấy, ngược lại null</returns>
        public async Task<Product?> GetAsync(int productID)
        {
            using var connection = GetConnection();

            string sql = @"
                            SELECT P.*, 
                                   C.CategoryName,
                                   S.SupplierName
                            FROM Products P
                            LEFT JOIN Categories C ON P.CategoryID = C.CategoryID
                            LEFT JOIN Suppliers S ON P.SupplierID = S.SupplierID
                            WHERE P.ProductID = @productID";
            return await connection.QueryFirstOrDefaultAsync<Product>(sql, new { productID });
        }

        /// <summary>
        /// Cập nhật thông tin mặt hàng trong cơ sở dữ liệu
        /// </summary>
        /// <param name="data">Dữ liệu mặt hàng cần cập nhật</param>
        /// <returns>True nếu cập nhật thành công, ngược lại False</returns>
        public async Task<bool> UpdateAsync(Product data)
        {
            using var connection = GetConnection();

            string sql = @"UPDATE Products
                   SET ProductName=@ProductName,
                       Unit=@Unit,
                       Price=@Price,
                       Photo=@Photo,
                       CategoryID=@CategoryID,
                       SupplierID=@SupplierID,
                       ProductDescription=@ProductDescription,
                       IsSelling=@IsSelling
                   WHERE ProductID=@ProductID";

            return await connection.ExecuteAsync(sql, data) > 0;
        }

        /// <summary>
        /// Kiểm tra mặt hàng có đang được tham chiếu trong bảng OrderDetails hay không
        /// </summary>
        /// <param name="productID">Mã mặt hàng cần kiểm tra</param>
        /// <returns>True nếu mặt hàng đang được sử dụng trong đơn hàng</returns>
        public async Task<bool> IsUsedAsync(int productID)
        {
            using var connection = GetConnection();

            string sql = "SELECT COUNT(*) FROM OrderDetails WHERE ProductID=@productID";
            int count = await connection.ExecuteScalarAsync<int>(sql, new { productID });

            return count > 0;
        }

        /// <summary>
        /// Tìm kiếm và lấy danh sách mặt hàng dưới dạng phân trang.
        /// Hỗ trợ lọc theo tên, loại hàng, nhà cung cấp và khoảng giá.
        /// </summary>
        /// <param name="input">Thông tin tìm kiếm và phân trang cho mặt hàng</param>
        /// <returns>Kết quả phân trang chứa danh sách mặt hàng</returns>
        public async Task<PagedResult<Product>> ListAsync(ProductSearchInput input)
        {
            using var connection = GetConnection();

            string where = "WHERE 1=1 ";

            if (!string.IsNullOrWhiteSpace(input.SearchValue))
                where += " AND P.ProductName LIKE @search ";

            if (input.CategoryID > 0)
                where += " AND P.CategoryID = @CategoryID "; 

            if (input.SupplierID > 0)
                where += " AND P.SupplierID = @SupplierID "; 

            if (input.MinPrice > 0)
                where += " AND P.Price >= @MinPrice "; 

            if (input.MaxPrice > 0)
                where += " AND P.Price <= @MaxPrice "; 

            string sqlCount = $@"
                                SELECT COUNT(*)
                                FROM Products P
                                {where}";

            string sqlData = $@"
                                SELECT P.ProductID, P.ProductName, P.Unit, P.Price, P.Photo,
                                       P.CategoryID, P.SupplierID, P.IsSelling,
                                       C.CategoryName, S.SupplierName
                                FROM Products P
                                LEFT JOIN Categories C ON P.CategoryID = C.CategoryID
                                LEFT JOIN Suppliers S ON P.SupplierID = S.SupplierID
                                {where}
                                ORDER BY P.ProductName
                                OFFSET @offset ROWS
                                FETCH NEXT @pagesize ROWS ONLY";

            var param = new
            {
                search = $"%{input.SearchValue}%",
                input.CategoryID,
                input.SupplierID,
                input.MinPrice,
                input.MaxPrice,
                offset = (input.Page - 1) * input.PageSize,
                pagesize = input.PageSize
            };

            int count = await connection.ExecuteScalarAsync<int>(sqlCount, param);

            var data = await connection.QueryAsync<Product>(sqlData, param);

            return new PagedResult<Product>()
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = count,
                DataItems = data.ToList()
            };
        }

        // ATTRIBUTE

        /// <summary>
        /// Lấy danh sách tất cả thuộc tính của một mặt hàng
        /// </summary>
        /// <param name="productID">Mã mặt hàng cần lấy thuộc tính</param>
        /// <returns>Danh sách các thuộc tính của mặt hàng</returns>
        public async Task<List<ProductAttribute>> ListAttributesAsync(int productID)
        {
            using var connection = GetConnection();
            string sql = "SELECT * FROM ProductAttributes WHERE ProductID=@productID";
            var data = await connection.QueryAsync<ProductAttribute>(sql, new { productID });
            return data.ToList();
        }

        /// <summary>
        /// Lấy thông tin của một thuộc tính mặt hàng theo mã
        /// </summary>
        /// <param name="attributeID">Mã thuộc tính cần lấy thông tin</param>
        /// <returns>Đối tượng ProductAttribute nếu tìm thấy, ngược lại null</returns>
        public async Task<ProductAttribute?> GetAttributeAsync(long attributeID)
        {
            using var connection = GetConnection();
            string sql = "SELECT * FROM ProductAttributes WHERE AttributeID=@attributeID";
            return await connection.QueryFirstOrDefaultAsync<ProductAttribute>(sql, new { attributeID });
        }

        /// <summary>
        /// Thêm mới một thuộc tính cho mặt hàng
        /// </summary>
        /// <param name="data">Thông tin thuộc tính cần thêm</param>
        /// <returns>Mã AttributeID vừa được tạo</returns>
        public async Task<long> AddAttributeAsync(ProductAttribute data)
        {
            using var connection = GetConnection();

            string sql = @"INSERT INTO ProductAttributes(ProductID,AttributeName,AttributeValue,DisplayOrder)
                           VALUES(@ProductID,@AttributeName,@AttributeValue,@DisplayOrder);
                           SELECT SCOPE_IDENTITY();";

            return await connection.ExecuteScalarAsync<long>(sql, data);
        }

        /// <summary>
        /// Cập nhật thông tin thuộc tính của mặt hàng
        /// </summary>
        /// <param name="data">Dữ liệu thuộc tính cần cập nhật</param>
        /// <returns>True nếu cập nhật thành công, ngược lại False</returns>
        public async Task<bool> UpdateAttributeAsync(ProductAttribute data)
        {
            using var connection = GetConnection();

            string sql = @"UPDATE ProductAttributes
                           SET AttributeName=@AttributeName,
                               AttributeValue=@AttributeValue,
                               DisplayOrder=@DisplayOrder
                           WHERE AttributeID=@AttributeID";

            return await connection.ExecuteAsync(sql, data) > 0;
        }

        /// <summary>
        /// Xóa một thuộc tính của mặt hàng theo mã
        /// </summary>
        /// <param name="attributeID">Mã thuộc tính cần xóa</param>
        /// <returns>True nếu xóa thành công, ngược lại False</returns>
        public async Task<bool> DeleteAttributeAsync(long attributeID)
        {
            using var connection = GetConnection();
            string sql = "DELETE FROM ProductAttributes WHERE AttributeID=@attributeID";
            return await connection.ExecuteAsync(sql, new { attributeID }) > 0;
        }

        // PHOTO

        /// <summary>
        /// Lấy danh sách tất cả ảnh của một mặt hàng
        /// </summary>
        /// <param name="productID">Mã mặt hàng cần lấy danh sách ảnh</param>
        /// <returns>Danh sách các ảnh của mặt hàng</returns>
        public async Task<List<ProductPhoto>> ListPhotosAsync(int productID)
        {
            using var connection = GetConnection();
            string sql = "SELECT * FROM ProductPhotos WHERE ProductID=@productID";
            var data = await connection.QueryAsync<ProductPhoto>(sql, new { productID });
            return data.ToList();
        }

        /// <summary>
        /// Lấy thông tin của một ảnh mặt hàng theo mã
        /// </summary>
        /// <param name="photoID">Mã ảnh cần lấy thông tin</param>
        /// <returns>Đối tượng ProductPhoto nếu tìm thấy, ngược lại null</returns>
        public async Task<ProductPhoto?> GetPhotosAsync(long photoID)
        {
            using var connection = GetConnection();
            string sql = "SELECT * FROM ProductPhotos WHERE PhotoID=@photoID";
            return await connection.QueryFirstOrDefaultAsync<ProductPhoto>(sql, new { photoID });
        }

        /// <summary>
        /// Thêm mới một ảnh cho mặt hàng
        /// </summary>
        /// <param name="data">Thông tin ảnh cần thêm</param>
        /// <returns>Mã PhotoID vừa được tạo</returns>
        public async Task<long> AddPhotoAsync(ProductPhoto data)
        {
            using var connection = GetConnection();

            string sql = @"INSERT INTO ProductPhotos(ProductID,Photo,Description,DisplayOrder,IsHidden)
                           VALUES(@ProductID,@Photo,@Description,@DisplayOrder,@IsHidden);
                           SELECT SCOPE_IDENTITY();";

            return await connection.ExecuteScalarAsync<long>(sql, data);
        }

        /// <summary>
        /// Cập nhật thông tin ảnh của mặt hàng
        /// </summary>
        /// <param name="data">Dữ liệu ảnh cần cập nhật</param>
        /// <returns>True nếu cập nhật thành công, ngược lại False</returns>
        public async Task<bool> UpdatePhotoAsync(ProductPhoto data)
        {
            using var connection = GetConnection();

            string sql = @"UPDATE ProductPhotos
                           SET Photo=@Photo,
                               Description=@Description,
                               DisplayOrder=@DisplayOrder,
                               IsHidden=@IsHidden
                           WHERE PhotoID=@PhotoID";

            return await connection.ExecuteAsync(sql, data) > 0;
        }

        /// <summary>
        /// Xóa một ảnh của mặt hàng theo mã
        /// </summary>
        /// <param name="photoID">Mã ảnh cần xóa</param>
        /// <returns>True nếu xóa thành công, ngược lại False</returns>
        public async Task<bool> DeletePhotoAsync(long photoID)
        {
            using var connection = GetConnection();
            string sql = "DELETE FROM ProductPhotos WHERE PhotoID=@photoID";
            return await connection.ExecuteAsync(sql, new { photoID }) > 0;
        }
    }
}