using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020279.Admin;
using SV22T1020279.BusinessLayers;
using SV22T1020279.Models.Catalog;
using SV22T1020279.Models.Sales;

namespace SV22T1020279.Admin.Controllers
{
    /// <summary>
    /// Controller quản lý đơn hàng trong Admin: tìm kiếm, tạo đơn hàng mới,
    /// xử lý trạng thái đơn hàng (duyệt, từ chối, giao hàng, hoàn tất, hủy, xóa)
    /// và quản lý chi tiết mặt hàng trong đơn.
    /// Yêu cầu quyền Administrator hoặc Sales.
    /// </summary>
    [Authorize(Roles = $"{WebUserRoles.Administrator},{WebUserRoles.Sales}")]
    public class OrderController : Controller
    {
        public const string SEARCH_ORDER = "SearchOrder";
        public const string SEARCH_PRODUCT = "SearchProduct";
        public const string DRAFT_ORDER = "DraftOrder";

        #region Các chuc nang tìm kiếm đon hàng
        /// <summary>
        /// Hiển thị trang danh sách đơn hàng với điều kiện tìm kiếm từ session.
        /// </summary>
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<OrderSearchInput>(SEARCH_ORDER);

            if (input == null)
            {
                input = new OrderSearchInput()
                {
                    Page = 1,
                    PageSize = 10,
                    SearchValue = "",
                    Status = null,
                    DateFrom = null,
                    DateTo = null
                };
            }

            return View(input);
        }

        /// <summary>
        /// Tìm kiếm đơn hàng theo điều kiện và trả về kết quả phân trang.
        /// </summary>
        public async Task<IActionResult> Search(OrderSearchInput input)
        {
            try
            {
                if (input.PageSize <= 0)
                    input.PageSize = 10;

                var result = await SalesDataService.ListOrdersAsync(input);

                ApplicationContext.SetSessionData(SEARCH_ORDER, input);

                return View(result);
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }
        #endregion

        #region Các chức năng liên quan đến tạo đơn hàng moi
        /// <summary>
        /// Hiển thị trang tạo đơn hàng mới với form tìm kiếm sản phẩm và thông tin khách hàng.
        /// </summary>
        public IActionResult Create()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(SEARCH_PRODUCT);
            if (input == null)
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = 3,
                    CategoryID = 0,
                    SupplierID = 0,
                    MinPrice = null,
                    MaxPrice = null,
                    SearchValue = ""
                };
            var draft = ApplicationContext.GetSessionData<Order>(DRAFT_ORDER);
            ViewBag.DraftOrder = draft;

            return View(input);
        }

        /// <summary>
        /// Tìm kiếm sản phẩm để thêm vào đơn hàng đang tạo.
        /// </summary>
        public async Task<IActionResult> SearchProduct(ProductSearchInput input)
        {
            try
            {
                var result = await CatalogDataService.ListProductsAsync(input);
                ApplicationContext.SetSessionData(SEARCH_PRODUCT, input);
                return View(result);
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }
        /// <summary>
        /// Hiển thị giỏ hàng
        /// </summary>
        /// <returns></returns>
        public IActionResult ShowCart()
        {
            var cart = ShoppingCartHelper.GetShoppingCart();
            return View(cart);
        }

        /// <summary>
        /// Bổ sung hàng vào giỏ
        /// </summary>
        /// <param name="productID"></param>
        /// <param name="quantity"></param>
        /// <param name="salePrice"></param>
        /// <returns>
        /// Chuỗi Json khác rỗng thông báo lỗi nếu không thành công,
        /// nguoc lại trả về chuỗi json rỗng
        /// </returns>
        [HttpPost]
        public async Task<IActionResult> AddCartItem(int productID, int quantity, decimal salePrice)
        {
            try
            {
                var product = await CatalogDataService.GetProductAsync(productID);
                if (product == null)
                    return Json(new ApiResult(0, "Mat hàng không tồn tại"));

                if (quantity <= 0)
                {
                    return Json(new ApiResult(0, "Số lượng mặt hàng được thêm phải lớn hơn 0."));
                }

                if (salePrice < 0)
                {
                    return Json(new ApiResult(0, "Giá bán không hợp lệ (không được nhỏ hơn 0)."));
                }

                var item = new OrderDetailViewInfo()
                {
                    ProductID = productID,
                    ProductName = product.ProductName,
                    Unit = product.Unit,
                    Photo = string.IsNullOrEmpty(product.Photo) ? "nophoto.png" : product.Photo,
                    Quantity = quantity,
                    SalePrice = salePrice
                };

                ShoppingCartHelper.AddItemToCart(item);
                return Json(new ApiResult(1, ""));
            }
            catch (Exception)
            {
                return Json(new ApiResult(0, "Có lỗi xảy ra. Vui lòng thử lại."));
            }
        }

        /// <summary>
        /// Cập nhật thông tin của một mat hàng trong giỏ hàng
        /// </summary>
        /// <param name="id"></param>
        /// <param name="productId"></param>
        /// <returns></returns>
        public IActionResult EditCartItem(int productId = 0)
        {
            var item = ShoppingCartHelper.GetCartItem(productId);
            return PartialView(item);
        }

        /// <summary>
        /// Cập nhật mat hàng trong giỏ
        /// </summary>
        /// <param name="productId"></param>
        /// <param name="quantity"></param>
        /// <param name="salePrice"></param>
        /// <returns></returns>
        [HttpPost]
        public IActionResult UpdateCartItem(int productId, int quantity, decimal salePrice)
        {
            // 1. Kiểm tra số lượng (phải lớn hơn 0)
            if (quantity <= 0)
            {
                return Json(new ApiResult(0, "Số lượng mặt hàng phải lớn hơn 0. Nếu muốn xóa, vui lòng dùng nút Xóa."));
            }

            // 2. Kiểm tra giá bán (không được là số âm)
            if (salePrice < 0)
            {
                return Json(new ApiResult(0, "Giá bán không hợp lệ (không được nhỏ hơn 0)."));
            }

            ShoppingCartHelper.UpdateCartItem(productId, quantity, salePrice);
            return Json(new ApiResult(1, ""));
        }
        /// <summary>
        /// Xóa hàng trong giỏ hoặc trong chi tiết đơn hàng
        /// </summary>
        /// <param name="id">0: Hàng trong giỏ, khác 0: mã của đơn hàng</param>
        /// <param name="productId"></param>
        /// <returns></returns>
        // Order/DeleteCartItem/{id}?productId={productId}
        public IActionResult DeleteCartItem(int productId = 0)
        {
            //POST: Xoá khỏi giỏ
            if(Request.Method == "POST")
            {
                ShoppingCartHelper.RemoveItemFromCart(productId);
                return Json(new ApiResult(1, ""));
            }
            //GET: Hiển thị hộp thoại để xác nhận
            ViewBag.ProductID = productId;
            return PartialView();
        }
        /// <summary>
        /// Xóa giỏ hàng
        /// </summary>
        /// <returns></returns>

        // Order/ClearCart
        public IActionResult ClearCart()
        {
            if (Request.Method == "POST")
            {
                ShoppingCartHelper.ClearCart();
                return Json(new ApiResult(1, ""));
            }

            return PartialView();
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="customerID"></param>
        /// <param name="province"></param>
        /// <param name="address"></param>
        /// <returns></returns>
        /// <summary>
        /// Tạo đơn hàng mới từ giỏ hàng hiện tại. Kiểm tra giỏ hàng, khách hàng và địa chỉ giao hàng.
        /// Trả về JSON với mã đơn hàng nếu thành công.
        /// </summary>
        [HttpPost]
        [HttpPost]
        public async Task<IActionResult> CreateOrder(int customerID = 0, string province = "", string address = "")
        {
            try
            {
                var cart = ShoppingCartHelper.GetShoppingCart();

                if (cart.Count == 0) return Json(new ApiResult(0, "Giỏ hàng đang trống"));
                if (customerID == 0) return Json(new ApiResult(0, "Vui lòng chọn khách hàng"));
                if (string.IsNullOrWhiteSpace(province)) return Json(new ApiResult(0, "Vui lòng chọn Tỉnh/Thành phố"));

                int employeeID = Convert.ToInt32(User.GetUserData()?.UserId);

                int orderID = await SalesDataService.AddOrderAsync(customerID, province, address, cart);

                if (orderID > 0)
                {
                    ShoppingCartHelper.ClearCart();
                    ApplicationContext.SetSessionData(DRAFT_ORDER, null!);
                    return Json(new ApiResult(orderID, ""));
                }
                else
                {
                    return Json(new ApiResult(0, "Lập đơn hàng thất bại. Vui lòng thử lại sau."));
                }
            }
            catch (Exception)
            {
                return Json(new ApiResult(0, "Có lỗi xảy ra. Vui lòng thử lại."));
            }
        }

        /// <summary>
        /// Lưu thông tin đơn hàng nháp vào session để khôi phục khi người dùng quay lại trang.
        /// </summary>
        [HttpPost]
        public IActionResult SaveDraftOrder(int customerID = 0, string province = "", string address = "")
        {
            // Tạo 1 object Order tạm để lưu thông tin nháp
            var draft = new Order
            {
                CustomerID = customerID == 0 ? null : customerID,
                DeliveryProvince = province,
                DeliveryAddress = address
            };
            ApplicationContext.SetSessionData(DRAFT_ORDER, draft);
            return Json(new { success = true });
        }

        #endregion

        #region Các chuc nang xem và xu lý đon hàng
        /// <summary>
        /// Hiển thị trang chi tiết đơn hàng kèm danh sách mặt hàng trong đơn.
        /// </summary>
        public async Task<IActionResult> Detail(int id = 0)
        {
            try
            {
                var order = await SalesDataService.GetOrderAsync(id);
                if (order == null)
                {
                    return RedirectToAction("Index");
                }

                var details = await SalesDataService.ListDetailsAsync(id);

                ViewBag.Details = details;

                return View(order);
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Hiển thị popup xác nhận duyệt đơn hàng (GET) và xử lý duyệt (POST).
        /// </summary>
        [HttpGet]
        public IActionResult Accept(int id)
        {
            ViewBag.OrderID = id;
            return PartialView();
        }
        [HttpPost]
        public async Task<IActionResult> Accept(int id, IFormCollection form)
        {
            try
            {
                int employeeID = Convert.ToInt32(User.GetUserData()?.UserId);
                bool result = await SalesDataService.AcceptOrderAsync(id, employeeID);
                TempData["Success"] = result ? $"Đã duyệt đơn hàng #{id} thành công!" : $"Không thể duyệt đơn hàng #{id}!";
                return RedirectToAction("Detail", new { id = id });
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Hiển thị popup chọn người giao hàng (GET) và xử lý giao hàng (POST).
        /// </summary>
        [HttpGet]
        public IActionResult Shipping(int id)
        {
            ViewBag.OrderID = id;
            return PartialView();
        }
        [HttpPost]
        public async Task<IActionResult> Shipping(int id, int shipperID)
        {
            try
            {
                if (shipperID <= 0)
                {
                    TempData["Error"] = "Vui lòng chọn người giao hàng!";
                    return RedirectToAction("Detail", new { id = id });
                }
                bool result = await SalesDataService.ShipOrderAsync(id, shipperID);
                TempData["Success"] = result ? $"Đã chuyển đơn hàng #{id} cho shipper thành công!" : $"Không thể chuyển đơn hàng #{id}!";
                return RedirectToAction("Detail", new { id = id });
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Hiển thị popup xác nhận hoàn tất đơn hàng (GET) và xử lý hoàn tất (POST).
        /// </summary>
        [HttpGet]
        public IActionResult Finish(int id)
        {
            ViewBag.OrderID = id;
            return PartialView();
        }
        [HttpPost]
        public async Task<IActionResult> Finish(int id, IFormCollection form)
        {
            try
            {
                bool result = await SalesDataService.CompleteOrderAsync(id);
                TempData["Success"] = result ? $"Đơn hàng #{id} đã hoàn tất thành công!" : $"Không thể hoàn tất đơn hàng #{id}!";
                return RedirectToAction("Detail", new { id = id });
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Hiển thị popup xác nhận hủy đơn hàng (GET) và xử lý hủy (POST).
        /// </summary>
        [HttpGet]
        public IActionResult Cancel(int id)
        {
            ViewBag.OrderID = id;
            return PartialView();
        }
        [HttpPost]
        public async Task<IActionResult> Cancel(int id, IFormCollection form)
        {
            try
            {
                int employeeID = Convert.ToInt32(User.GetUserData()?.UserId);
                bool result = await SalesDataService.CancelOrderAsync(id, employeeID);
                TempData["Success"] = result ? $"Đã hủy đơn hàng #{id} thành công!" : $"Không thể hủy đơn hàng #{id}!";
                return RedirectToAction("Detail", new { id = id });
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Hiển thị popup xác nhận từ chối đơn hàng (GET) và xử lý từ chối (POST).
        /// </summary>
        [HttpGet]
        public IActionResult Reject(int id)
        {
            ViewBag.OrderID = id;
            return PartialView();
        }
        [HttpPost]
        public async Task<IActionResult> Reject(int id, IFormCollection form)
        {
            try
            {
                int employeeID = Convert.ToInt32(User.GetUserData()?.UserId);
                bool result = await SalesDataService.RejectOrderAsync(id, employeeID);
                TempData["Success"] = result ? $"Đã từ chối đơn hàng #{id} thành công!" : $"Không thể từ chối đơn hàng #{id}!";
                return RedirectToAction("Detail", new { id = id });
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Hiển thị popup xác nhận xóa đơn hàng (GET) và xử lý xóa (POST).
        /// </summary>
        [HttpGet]
        public IActionResult Delete(int id)
        {
            ViewBag.OrderID = id;
            return PartialView();
        }
        [HttpPost]
        public async Task<IActionResult> Delete(int id, IFormCollection form)
        {
            try
            {
                bool result = await SalesDataService.DeleteOrderAsync(id);
                if (result)
                {
                    TempData["Success"] = $"Đã xóa đơn hàng #{id} thành công!";
                    return RedirectToAction("Index");
                }
                TempData["Error"] = $"Không thể xóa đơn hàng #{id} vì trạng thái không cho phép!";
                return RedirectToAction("Detail", new { id = id });
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Hiển thị popup chỉnh sửa mặt hàng trong đơn hàng (GET).
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> EditDetail(int id = 0, int productId = 0)
        {
            try
            {
                var detail = await SalesDataService.GetDetailAsync(id, productId);
                if (detail == null)
                {
                    return Content("Không tìm thấy thông tin mặt hàng này!");
                }
                return PartialView(detail);
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Lưu thay đổi số lượng và giá bán của mặt hàng trong đơn hàng (POST).
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> UpdateDetail(int orderID, int productID, int quantity, decimal salePrice)
        {
            try
            {
                var data = new OrderDetail()
                {
                    OrderID = orderID,
                    ProductID = productID,
                    Quantity = quantity,
                    SalePrice = salePrice
                };
                await SalesDataService.UpdateDetailAsync(data);

                return RedirectToAction("Detail", new { id = orderID });
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Hiển thị popup xác nhận xóa mặt hàng khỏi đơn hàng (GET).
        /// </summary>
        [HttpGet]
        public IActionResult DeleteDetail(int id = 0, int productId = 0)
        {
            ViewBag.OrderID = id;
            ViewBag.ProductID = productId;
            return PartialView();
        }

        /// <summary>
        /// Xóa mặt hàng khỏi đơn hàng sau khi xác nhận (POST).
        /// </summary>
        [HttpPost]
        [ActionName("DeleteDetail")]
        public async Task<IActionResult> ConfirmDeleteDetail(int orderID, int productID)
        {
            try
            {
                await SalesDataService.DeleteDetailAsync(orderID, productID);

                return RedirectToAction("Detail", new { id = orderID });
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }
        #endregion
    }
}
