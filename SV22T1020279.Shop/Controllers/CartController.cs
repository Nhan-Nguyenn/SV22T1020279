using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020279.BusinessLayers;
using SV22T1020279.Models.Sales;

namespace SV22T1020279.Shop.Controllers
{
    /// <summary>
    /// Controller xử lý các chức năng liên quan đến giỏ hàng của khách hàng:
    /// xem giỏ hàng, thêm/cập nhật/xóa sản phẩm và xóa toàn bộ giỏ hàng.
    /// </summary>
    [AllowAnonymous]
    public class CartController : Controller
    {
        /// <summary>
        /// Hiển thị trang giỏ hàng với danh sách các sản phẩm hiện có trong giỏ.
        /// </summary>
        /// <returns>View giỏ hàng với danh sách mặt hàng từ session.</returns>
        public IActionResult Index()
        {
            var cart = ShoppingCartHelper.GetShoppingCart();
            return View(cart);
        }

        /// <summary>
        /// Thêm một sản phẩm vào giỏ hàng thông qua AJAX.
        /// Kiểm tra sản phẩm tồn tại, đang bán và số lượng hợp lệ trước khi thêm.
        /// </summary>
        /// <param name="request">Đối tượng chứa mã sản phẩm và số lượng cần thêm.</param>
        /// <returns>JSON với trạng thái thành công và tổng số lượng sản phẩm trong giỏ.</returns>
        [HttpPost]
        public async Task<IActionResult> AddToCart([FromBody] AddToCartRequest request)
        {
            try
            {
                var product = await CatalogDataService.GetProductAsync(request.ProductId);
                if (product == null || !product.IsSelling)
                    return Json(new { success = false, message = "Sản phẩm không tồn tại hoặc đã hết hàng" });

                if (request.Quantity <= 0)
                    return Json(new { success = false, message = "Số lượng không hợp lệ" });

                var item = new OrderDetailViewInfo
                {
                    ProductID = product.ProductID,
                    ProductName = product.ProductName,
                    Unit = product.Unit,
                    Photo = product.Photo ?? "",
                    Quantity = request.Quantity,
                    SalePrice = product.Price
                };

                ShoppingCartHelper.AddItemToCart(item);
                return Json(new { success = true, cartCount = ShoppingCartHelper.GetCartItemCount() });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[ERROR] Cart.AddToCart: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra. Vui lòng thử lại." });
            }
        }

        /// <summary>
        /// Cập nhật số lượng của một sản phẩm trong giỏ hàng thông qua AJAX.
        /// Nếu số lượng nhỏ hơn hoặc bằng 0, sản phẩm sẽ bị xóa khỏi giỏ.
        /// </summary>
        /// <param name="request">Đối tượng chứa mã sản phẩm và số lượng mới.</param>
        /// <returns>JSON với trạng thái thành công và tổng giá trị giỏ hàng sau khi cập nhật.</returns>
        [HttpPost]
        public IActionResult UpdateQuantity([FromBody] UpdateQuantityRequest request)
        {
            try
            {
                if (request.Quantity <= 0)
                    ShoppingCartHelper.RemoveItemFromCart(request.ProductId);
                else
                {
                    var item = ShoppingCartHelper.GetCartItem(request.ProductId);
                    if (item != null)
                        ShoppingCartHelper.UpdateCartItem(request.ProductId, request.Quantity, item.SalePrice);
                }
                return Json(new { success = true, cartTotal = ShoppingCartHelper.GetCartTotal() });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[ERROR] Cart.UpdateQuantity: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra. Vui lòng thử lại." });
            }
        }

        /// <summary>
        /// Xóa một sản phẩm khỏi giỏ hàng thông qua AJAX.
        /// </summary>
        /// <param name="request">Đối tượng chứa mã sản phẩm cần xóa.</param>
        /// <returns>JSON với trạng thái thành công và tổng số lượng sản phẩm còn lại trong giỏ.</returns>
        [HttpPost]
        public IActionResult RemoveItem([FromBody] RemoveItemRequest request)
        {
            try
            {
                ShoppingCartHelper.RemoveItemFromCart(request.ProductId);
                return Json(new { success = true, cartCount = ShoppingCartHelper.GetCartItemCount() });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[ERROR] Cart.RemoveItem: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra. Vui lòng thử lại." });
            }
        }

        /// <summary>
        /// Xóa toàn bộ sản phẩm trong giỏ hàng và chuyển hướng về trang giỏ hàng.
        /// </summary>
        /// <returns>Chuyển hướng về trang danh sách giỏ hàng (Index).</returns>
        public IActionResult ClearCart()
        {
            ShoppingCartHelper.ClearCart();
            return RedirectToAction("Index");
        }

        /// <summary>
        /// Model yêu cầu thêm sản phẩm vào giỏ hàng, nhận từ body của HTTP POST.
        /// </summary>
        public class AddToCartRequest
        {
            /// <summary>Mã sản phẩm cần thêm vào giỏ hàng.</summary>
            public int ProductId { get; set; }

            /// <summary>Số lượng sản phẩm cần thêm. Mặc định là 1.</summary>
            public int Quantity { get; set; } = 1;
        }

        /// <summary>
        /// Model yêu cầu cập nhật số lượng sản phẩm trong giỏ hàng, nhận từ body của HTTP POST.
        /// </summary>
        public class UpdateQuantityRequest
        {
            /// <summary>Mã sản phẩm cần cập nhật số lượng.</summary>
            public int ProductId { get; set; }

            /// <summary>Số lượng mới của sản phẩm. Nếu nhỏ hơn hoặc bằng 0, sản phẩm sẽ bị xóa.</summary>
            public int Quantity { get; set; }
        }

        /// <summary>
        /// Model yêu cầu xóa sản phẩm khỏi giỏ hàng, nhận từ body của HTTP POST.
        /// </summary>
        public class RemoveItemRequest
        {
            /// <summary>Mã sản phẩm cần xóa khỏi giỏ hàng.</summary>
            public int ProductId { get; set; }
        }
    }
}
