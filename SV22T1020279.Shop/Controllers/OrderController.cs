using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020279.BusinessLayers;
using SV22T1020279.Models.Sales;

namespace SV22T1020279.Shop.Controllers
{
    /// <summary>
    /// Controller xử lý các chức năng liên quan đến đơn hàng của khách hàng:
    /// thanh toán, đặt hàng, xem lịch sử đơn hàng và chi tiết đơn hàng.
    /// Yêu cầu khách hàng phải đăng nhập để truy cập.
    /// </summary>
    [Authorize]
    public class OrderController : Controller
    {
        /// <summary>
        /// Lấy mã khách hàng (CustomerID) của người dùng đang đăng nhập từ cookie claims.
        /// </summary>
        /// <returns>Mã khách hàng dạng số nguyên, hoặc 0 nếu không xác định được.</returns>
        private int GetCurrentCustomerID()
        {
            var data = User.GetCustomerData();
            if (data == null || string.IsNullOrEmpty(data.UserId)) return 0;
            return int.TryParse(data.UserId, out int id) ? id : 0;
        }

        /// <summary>
        /// Hiển thị trang thanh toán với danh sách sản phẩm trong giỏ hàng.
        /// Nếu giỏ hàng rỗng, chuyển hướng về trang giỏ hàng.
        /// </summary>
        /// <returns>View trang thanh toán với danh sách mặt hàng trong giỏ, hoặc chuyển hướng về giỏ hàng.</returns>
        public IActionResult Checkout()
        {
            try
            {
                var cart = ShoppingCartHelper.GetShoppingCart();
                if (cart.Count == 0)
                    return RedirectToAction("Index", "Cart");
                return View(cart);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[ERROR] Order.Checkout: {ex.Message}");
                return RedirectToAction("Error", "Home");
            }
        }

        /// <summary>
        /// Xử lý yêu cầu đặt hàng từ trang thanh toán. Kiểm tra địa chỉ giao hàng,
        /// tạo đơn hàng mới trong hệ thống và xóa giỏ hàng sau khi đặt thành công.
        /// </summary>
        /// <param name="deliveryAddress">Địa chỉ giao hàng chi tiết của khách hàng.</param>
        /// <param name="deliveryProvince">Tỉnh/thành phố giao hàng.</param>
        /// <returns>Chuyển hướng đến trang đặt hàng thành công nếu thành công; trả về View với lỗi nếu thất bại.</returns>
        [HttpPost]
        public async Task<IActionResult> PlaceOrder(string deliveryAddress, string deliveryProvince)
        {
            try
            {
                var cart = ShoppingCartHelper.GetShoppingCart();
                if (cart.Count == 0)
                    return RedirectToAction("Index", "Cart");

                if (string.IsNullOrWhiteSpace(deliveryAddress))
                    ModelState.AddModelError("deliveryAddress", "Vui lòng nhập địa chỉ giao hàng");

                if (string.IsNullOrWhiteSpace(deliveryProvince))
                    ModelState.AddModelError("deliveryProvince", "Vui lòng chọn tỉnh/thành phố");

                if (!ModelState.IsValid)
                    return View("Checkout", cart);

                int customerId = GetCurrentCustomerID();
                if (customerId <= 0)
                    return RedirectToAction("Login", "Account");

                int orderId = await SalesDataService.AddOrderAsync(customerId, deliveryProvince, deliveryAddress, cart);

                if (orderId <= 0)
                {
                    ModelState.AddModelError("", "Đặt hàng thất bại. Vui lòng thử lại.");
                    return View("Checkout", cart);
                }

                ShoppingCartHelper.ClearCart();
                return RedirectToAction("OrderSuccess", new { orderId });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[ERROR] Order.PlaceOrder: {ex.Message}");
                return RedirectToAction("Error", "Home");
            }
        }

        /// <summary>
        /// Hiển thị trang xác nhận đặt hàng thành công với thông tin chi tiết đơn hàng vừa tạo.
        /// Kiểm tra đơn hàng thuộc về khách hàng đang đăng nhập trước khi hiển thị.
        /// </summary>
        /// <param name="orderId">Mã đơn hàng vừa được tạo thành công.</param>
        /// <returns>View trang đặt hàng thành công với thông tin đơn hàng, hoặc chuyển hướng nếu không hợp lệ.</returns>
        public async Task<IActionResult> OrderSuccess(int orderId)
        {
            try
            {
                int customerId = GetCurrentCustomerID();
                if (customerId <= 0)
                    return RedirectToAction("Login", "Account");

                var order = await SalesDataService.GetOrderByCustomerAsync(customerId, orderId);
                if (order == null)
                    return RedirectToAction("Index", "Home");

                return View(order);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[ERROR] Order.OrderSuccess: {ex.Message}");
                return RedirectToAction("Error", "Home");
            }
        }

        /// <summary>
        /// Lịch sử mua hàng - chỉ hiển thị đơn hàng đã hoàn tất.
        /// </summary>
        public async Task<IActionResult> MyOrders(int page = 1)
        {
            try
            {
                int customerId = GetCurrentCustomerID();
                if (customerId <= 0)
                    return RedirectToAction("Login", "Account");

                var input = new OrderSearchInput
                {
                    Page = page,
                    PageSize = 10,
                    Status = OrderStatusEnum.Completed
                };

                var orders = await SalesDataService.ListOrdersByCustomerAsync(customerId, input);
                return View(orders);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[ERROR] Order.MyOrders: {ex.Message}");
                return RedirectToAction("Error", "Home");
            }
        }

        /// <summary>
        /// Theo dõi trạng thái đơn hàng - lọc theo trạng thái.
        /// </summary>
        public async Task<IActionResult> TrackOrder(int page = 1, int status = 0)
        {
            try
            {
                int customerId = GetCurrentCustomerID();
                if (customerId <= 0)
                    return RedirectToAction("Login", "Account");

                var input = new OrderSearchInput
                {
                    Page = page,
                    PageSize = 10,
                    Status = status != 0 ? (OrderStatusEnum?)status : null
                };

                var orders = await SalesDataService.ListOrdersByCustomerAsync(customerId, input);
                ViewBag.Status = status;
                return View(orders);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[ERROR] Order.TrackOrder: {ex.Message}");
                return RedirectToAction("Error", "Home");
            }
        }

        /// <summary>
        /// Hiển thị trang chi tiết của một đơn hàng cụ thể, bao gồm danh sách sản phẩm trong đơn.
        /// Kiểm tra đơn hàng thuộc về khách hàng đang đăng nhập trước khi hiển thị.
        /// </summary>
        /// <param name="id">Mã đơn hàng cần xem chi tiết.</param>
        /// <returns>View chi tiết đơn hàng với danh sách sản phẩm, hoặc chuyển hướng nếu không tìm thấy.</returns>
        public async Task<IActionResult> OrderDetail(int id)
        {
            try
            {
                int customerId = GetCurrentCustomerID();
                if (customerId <= 0)
                    return RedirectToAction("Login", "Account");

                var order = await SalesDataService.GetOrderByCustomerAsync(customerId, id);
                if (order == null)
                    return RedirectToAction("MyOrders");

                ViewBag.OrderDetails = await SalesDataService.ListDetailsAsync(id);
                return View(order);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[ERROR] Order.OrderDetail: {ex.Message}");
                return RedirectToAction("Error", "Home");
            }
        }
    }
}
