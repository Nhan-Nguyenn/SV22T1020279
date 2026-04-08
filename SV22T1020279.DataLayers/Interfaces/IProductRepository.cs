using SV22T1020279.Models.Catalog;
using SV22T1020279.Models.Common;

namespace SV22T1020279.DataLayers.Interfaces
{
    /// <summary>
    /// Định nghĩa các phép xử lý dữ liệu liên quan đến mặt hàng,
    /// bao gồm thao tác trên mặt hàng, thuộc tính và ảnh của mặt hàng
    /// </summary>
    public interface IProductRepository
    {
        /// <summary>
        /// Tìm kiếm và lấy danh sách mặt hàng dưới dạng phân trang
        /// </summary>
        /// <param name="input">Thông tin tìm kiếm và phân trang cho mặt hàng</param>
        /// <returns>Kết quả phân trang chứa danh sách mặt hàng</returns>
        Task<PagedResult<Product>> ListAsync(ProductSearchInput input);

        /// <summary>
        /// Lấy thông tin chi tiết của một mặt hàng theo mã
        /// </summary>
        /// <param name="productID">Mã mặt hàng cần lấy thông tin</param>
        /// <returns>Đối tượng Product nếu tìm thấy, ngược lại null</returns>
        Task<Product?> GetAsync(int productID);

        /// <summary>
        /// Thêm mới một mặt hàng vào cơ sở dữ liệu
        /// </summary>
        /// <param name="data">Thông tin mặt hàng cần thêm</param>
        /// <returns>Mã mặt hàng (ProductID) vừa được tạo</returns>
        Task<int> AddAsync(Product data);

        /// <summary>
        /// Cập nhật thông tin mặt hàng
        /// </summary>
        /// <param name="data">Dữ liệu mặt hàng cần cập nhật</param>
        /// <returns>True nếu cập nhật thành công, ngược lại False</returns>
        Task<bool> UpdateAsync(Product data);

        /// <summary>
        /// Xóa mặt hàng khỏi cơ sở dữ liệu theo mã
        /// </summary>
        /// <param name="productID">Mã mặt hàng cần xóa</param>
        /// <returns>True nếu xóa thành công, ngược lại False</returns>
        Task<bool> DeleteAsync(int productID);

        /// <summary>
        /// Kiểm tra mặt hàng có đang được tham chiếu trong đơn hàng hay không
        /// </summary>
        /// <param name="productID">Mã mặt hàng cần kiểm tra</param>
        /// <returns>True nếu mặt hàng đang được sử dụng, ngược lại False</returns>
        Task<bool> IsUsedAsync(int productID);

        /// <summary>
        /// Lấy danh sách tất cả thuộc tính của một mặt hàng
        /// </summary>
        /// <param name="productID">Mã mặt hàng cần lấy thuộc tính</param>
        /// <returns>Danh sách các thuộc tính của mặt hàng</returns>
        Task<List<ProductAttribute>> ListAttributesAsync(int productID);

        /// <summary>
        /// Lấy thông tin của một thuộc tính mặt hàng theo mã
        /// </summary>
        /// <param name="attributeID">Mã thuộc tính cần lấy thông tin</param>
        /// <returns>Đối tượng ProductAttribute nếu tìm thấy, ngược lại null</returns>
        Task<ProductAttribute?> GetAttributeAsync(long attributeID);

        /// <summary>
        /// Thêm mới một thuộc tính cho mặt hàng
        /// </summary>
        /// <param name="data">Thông tin thuộc tính cần thêm</param>
        /// <returns>Mã thuộc tính (AttributeID) vừa được tạo</returns>
        Task<long> AddAttributeAsync(ProductAttribute data);

        /// <summary>
        /// Cập nhật thông tin thuộc tính của mặt hàng
        /// </summary>
        /// <param name="data">Dữ liệu thuộc tính cần cập nhật</param>
        /// <returns>True nếu cập nhật thành công, ngược lại False</returns>
        Task<bool> UpdateAttributeAsync(ProductAttribute data);

        /// <summary>
        /// Xóa một thuộc tính của mặt hàng theo mã
        /// </summary>
        /// <param name="attributeID">Mã thuộc tính cần xóa</param>
        /// <returns>True nếu xóa thành công, ngược lại False</returns>
        Task<bool> DeleteAttributeAsync(long attributeID);

        /// <summary>
        /// Lấy danh sách tất cả ảnh của một mặt hàng
        /// </summary>
        /// <param name="productID">Mã mặt hàng cần lấy danh sách ảnh</param>
        /// <returns>Danh sách các ảnh của mặt hàng</returns>
        Task<List<ProductPhoto>> ListPhotosAsync(int productID);

        /// <summary>
        /// Lấy thông tin của một ảnh mặt hàng theo mã
        /// </summary>
        /// <param name="photoID">Mã ảnh cần lấy thông tin</param>
        /// <returns>Đối tượng ProductPhoto nếu tìm thấy, ngược lại null</returns>
        Task<ProductPhoto?> GetPhotosAsync(long photoID);

        /// <summary>
        /// Thêm mới một ảnh cho mặt hàng
        /// </summary>
        /// <param name="data">Thông tin ảnh cần thêm</param>
        /// <returns>Mã ảnh (PhotoID) vừa được tạo</returns>
        Task<long> AddPhotoAsync(ProductPhoto data);

        /// <summary>
        /// Cập nhật thông tin ảnh của mặt hàng
        /// </summary>
        /// <param name="data">Dữ liệu ảnh cần cập nhật</param>
        /// <returns>True nếu cập nhật thành công, ngược lại False</returns>
        Task<bool> UpdatePhotoAsync(ProductPhoto data);

        /// <summary>
        /// Xóa một ảnh của mặt hàng theo mã
        /// </summary>
        /// <param name="photoID">Mã ảnh cần xóa</param>
        /// <returns>True nếu xóa thành công, ngược lại False</returns>
        Task<bool> DeletePhotoAsync(long photoID);
    }
}
