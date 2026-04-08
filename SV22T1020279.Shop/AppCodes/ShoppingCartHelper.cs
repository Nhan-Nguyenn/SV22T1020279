using SV22T1020279.Models.Sales;

namespace SV22T1020279.Shop
{
    /// <summary>
    /// Lớp tĩnh cung cấp các chức năng quản lý giỏ hàng của khách hàng.
    /// Dữ liệu giỏ hàng được lưu trữ trong session của người dùng.
    /// </summary>
    public static class ShoppingCartHelper
    {
        /// <summary>
        /// Khóa session dùng để lưu trữ dữ liệu giỏ hàng.
        /// </summary>
        private const string CART = "ShoppingCart";

        /// <summary>
        /// Lấy danh sách sản phẩm hiện có trong giỏ hàng từ session.
        /// Nếu chưa có giỏ hàng, tự động khởi tạo danh sách rỗng và lưu vào session.
        /// </summary>
        /// <returns>Danh sách các mặt hàng (<see cref="OrderDetailViewInfo"/>) trong giỏ hàng.</returns>
        public static List<OrderDetailViewInfo> GetShoppingCart()
        {
            var cart = ApplicationContext.GetSessionData<List<OrderDetailViewInfo>>(CART);
            if (cart == null)
            {
                cart = new List<OrderDetailViewInfo>();
                ApplicationContext.SetSessionData(CART, cart);
            }
            return cart;
        }

        /// <summary>
        /// Tìm và trả về một mặt hàng trong giỏ hàng theo mã sản phẩm.
        /// </summary>
        /// <param name="productID">Mã sản phẩm cần tìm trong giỏ hàng.</param>
        /// <returns>Đối tượng <see cref="OrderDetailViewInfo"/> nếu tìm thấy; ngược lại trả về <c>null</c>.</returns>
        public static OrderDetailViewInfo? GetCartItem(int productID)
        {
            return GetShoppingCart().Find(m => m.ProductID == productID);
        }

        /// <summary>
        /// Thêm một mặt hàng vào giỏ hàng. Nếu sản phẩm đã tồn tại trong giỏ,
        /// số lượng sẽ được cộng dồn và giá bán sẽ được cập nhật theo giá mới nhất.
        /// </summary>
        /// <param name="item">Mặt hàng cần thêm vào giỏ hàng.</param>
        public static void AddItemToCart(OrderDetailViewInfo item)
        {
            var cart = GetShoppingCart();
            var existItem = cart.Find(m => m.ProductID == item.ProductID);
            if (existItem == null)
            {
                cart.Add(item);
            }
            else
            {
                existItem.Quantity += item.Quantity;
                existItem.SalePrice = item.SalePrice;
            }
            ApplicationContext.SetSessionData(CART, cart);
        }

        /// <summary>
        /// Cập nhật số lượng và giá bán của một mặt hàng đã có trong giỏ hàng.
        /// Không thực hiện thay đổi nếu sản phẩm không tồn tại trong giỏ.
        /// </summary>
        /// <param name="productID">Mã sản phẩm cần cập nhật.</param>
        /// <param name="quantity">Số lượng mới của sản phẩm.</param>
        /// <param name="salePrice">Giá bán mới của sản phẩm.</param>
        public static void UpdateCartItem(int productID, int quantity, decimal salePrice)
        {
            var cart = GetShoppingCart();
            var item = cart.Find(m => m.ProductID == productID);
            if (item != null)
            {
                item.Quantity = quantity;
                item.SalePrice = salePrice;
                ApplicationContext.SetSessionData(CART, cart);
            }
        }

        /// <summary>
        /// Xóa một mặt hàng khỏi giỏ hàng theo mã sản phẩm.
        /// Không thực hiện thay đổi nếu sản phẩm không tồn tại trong giỏ.
        /// </summary>
        /// <param name="productID">Mã sản phẩm cần xóa khỏi giỏ hàng.</param>
        public static void RemoveItemFromCart(int productID)
        {
            var cart = GetShoppingCart();
            int index = cart.FindIndex(m => m.ProductID == productID);
            if (index >= 0)
            {
                cart.RemoveAt(index);
                ApplicationContext.SetSessionData(CART, cart);
            }
        }

        /// <summary>
        /// Xóa toàn bộ mặt hàng trong giỏ hàng, đặt lại giỏ hàng về trạng thái rỗng.
        /// </summary>
        public static void ClearCart()
        {
            ApplicationContext.SetSessionData(CART, new List<OrderDetailViewInfo>());
        }

        /// <summary>
        /// Tính tổng số lượng sản phẩm (tổng các đơn vị) hiện có trong giỏ hàng.
        /// </summary>
        /// <returns>Tổng số lượng sản phẩm trong giỏ hàng.</returns>
        public static int GetCartItemCount()
        {
            return GetShoppingCart().Sum(m => m.Quantity);
        }

        /// <summary>
        /// Tính tổng giá trị tiền hàng trong giỏ (số lượng nhân giá bán của từng mặt hàng).
        /// </summary>
        /// <returns>Tổng giá trị giỏ hàng dưới dạng số thập phân.</returns>
        public static decimal GetCartTotal()
        {
            return GetShoppingCart().Sum(m => m.Quantity * m.SalePrice);
        }
    }
}
