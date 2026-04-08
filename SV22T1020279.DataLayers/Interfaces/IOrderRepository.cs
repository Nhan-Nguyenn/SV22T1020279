using SV22T1020279.Models.Common;
using SV22T1020279.Models.Sales;

namespace SV22T1020279.DataLayers.Interfaces
{
    /// <summary>
    /// Định nghĩa các chức năng xử lý dữ liệu liên quan đến đơn hàng
    /// </summary>
    public interface IOrderRepository
    {
        /// <summary>
        /// Tìm kiếm và lấy danh sách đơn hàng dưới dạng phân trang
        /// </summary>
        /// <param name="input">Thông tin tìm kiếm và phân trang cho đơn hàng</param>
        /// <returns>Kết quả phân trang chứa danh sách thông tin đơn hàng</returns>
        Task<PagedResult<OrderViewInfo>> ListAsync(OrderSearchInput input);

        /// <summary>
        /// Lấy thông tin chi tiết của một đơn hàng theo mã đơn hàng
        /// </summary>
        /// <param name="orderID">Mã đơn hàng cần lấy thông tin</param>
        /// <returns>Thông tin đơn hàng nếu tìm thấy, ngược lại null</returns>
        Task<OrderViewInfo?> GetAsync(int orderID);

        /// <summary>
        /// Lập đơn hàng mới bao gồm thông tin đơn hàng và danh sách chi tiết mặt hàng
        /// </summary>
        /// <param name="data">Thông tin đơn hàng cần tạo</param>
        /// <param name="details">Danh sách chi tiết các mặt hàng trong đơn</param>
        /// <returns>Mã đơn hàng vừa được tạo, trả về 0 nếu thất bại</returns>
        Task<int> AddOrderAsync(Order data, IEnumerable<OrderDetailViewInfo> details);

        /// <summary>
        /// Cập nhật thông tin đơn hàng
        /// </summary>
        /// <param name="data">Dữ liệu đơn hàng cần cập nhật</param>
        /// <returns>True nếu cập nhật thành công, ngược lại False</returns>
        Task<bool> UpdateAsync(Order data);

        /// <summary>
        /// Xóa đơn hàng và toàn bộ chi tiết liên quan theo mã đơn hàng
        /// </summary>
        /// <param name="orderID">Mã đơn hàng cần xóa</param>
        /// <returns>True nếu xóa thành công, ngược lại False</returns>
        Task<bool> DeleteAsync(int orderID);

        /// <summary>
        /// Lấy danh sách tất cả mặt hàng trong một đơn hàng
        /// </summary>
        /// <param name="orderID">Mã đơn hàng cần lấy chi tiết</param>
        /// <returns>Danh sách thông tin chi tiết các mặt hàng trong đơn</returns>
        Task<List<OrderDetailViewInfo>> ListDetailsAsync(int orderID);

        /// <summary>
        /// Lấy thông tin chi tiết của một mặt hàng cụ thể trong đơn hàng
        /// </summary>
        /// <param name="orderID">Mã đơn hàng</param>
        /// <param name="productID">Mã mặt hàng</param>
        /// <returns>Thông tin chi tiết mặt hàng nếu tìm thấy, ngược lại null</returns>
        Task<OrderDetailViewInfo?> GetDetailAsync(int orderID, int productID);

        /// <summary>
        /// Bổ sung một mặt hàng vào đơn hàng
        /// </summary>
        /// <param name="data">Thông tin chi tiết mặt hàng cần thêm vào đơn</param>
        /// <returns>True nếu thêm thành công, ngược lại False</returns>
        Task<bool> AddDetailAsync(OrderDetail data);

        /// <summary>
        /// Cập nhật số lượng và giá bán của một mặt hàng trong đơn hàng
        /// </summary>
        /// <param name="data">Thông tin chi tiết mặt hàng cần cập nhật</param>
        /// <returns>True nếu cập nhật thành công, ngược lại False</returns>
        Task<bool> UpdateDetailAsync(OrderDetail data);

        /// <summary>
        /// Xóa một mặt hàng khỏi đơn hàng
        /// </summary>
        /// <param name="orderID">Mã đơn hàng</param>
        /// <param name="productID">Mã mặt hàng cần xóa khỏi đơn</param>
        /// <returns>True nếu xóa thành công, ngược lại False</returns>
        Task<bool> DeleteDetailAsync(int orderID, int productID);

        /// <summary>
        /// Lấy danh sách đơn hàng của một khách hàng cụ thể (dùng cho giao diện Shop)
        /// </summary>
        /// <param name="customerID">Mã khách hàng cần lấy danh sách đơn</param>
        /// <param name="input">Thông tin tìm kiếm và phân trang</param>
        /// <returns>Kết quả phân trang chứa danh sách đơn hàng của khách hàng</returns>
        Task<PagedResult<OrderViewInfo>> ListByCustomerAsync(int customerID, OrderSearchInput input);

        /// <summary>
        /// Lấy thông tin đơn hàng theo mã khách hàng và mã đơn hàng (dùng để kiểm tra quyền sở hữu)
        /// </summary>
        /// <param name="customerID">Mã khách hàng sở hữu đơn hàng</param>
        /// <param name="orderID">Mã đơn hàng cần lấy thông tin</param>
        /// <returns>Thông tin đơn hàng nếu khách hàng sở hữu đơn đó, ngược lại null</returns>
        Task<OrderViewInfo?> GetByCustomerAsync(int customerID, int orderID);
    }
}
