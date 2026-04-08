using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020279.BusinessLayers;
using SV22T1020279.Models.Catalog;
using SV22T1020279.Shop.Models;
using System.Diagnostics;

namespace SV22T1020279.Shop.Controllers
{
    /// <summary>
    /// Controller xử lý các chức năng trang chủ của Shop:
    /// hiển thị danh sách sản phẩm, tìm kiếm và xem chi tiết sản phẩm.
    /// </summary>
    [AllowAnonymous]
    public class HomeController : Controller
    {
        /// <summary>
        /// Khóa session dùng để lưu điều kiện tìm kiếm sản phẩm của trang Shop.
        /// </summary>
        public const string SEARCH_PRODUCT = "SearchProduct_Shop";

        /// <summary>
        /// Hiển thị trang chủ của Shop. Đọc điều kiện tìm kiếm từ session (nếu có)
        /// để giữ lại trạng thái tìm kiếm khi người dùng quay lại từ trang khác.
        /// Tải danh sách loại hàng để hiển thị bộ lọc.
        /// </summary>
        /// <returns>View trang chủ với điều kiện tìm kiếm và danh sách loại hàng.</returns>
        public async Task<IActionResult> Index()
        {
            try
            {
                // Đọc điều kiện tìm kiếm từ Session
                var input = ApplicationContext.GetSessionData<ProductSearchInput>(SEARCH_PRODUCT);
                if (input == null)
                {
                    input = new ProductSearchInput
                    {
                        Page = 1,
                        PageSize = ApplicationContext.PageSize,
                        SearchValue = "",
                        CategoryID = 0,
                        SupplierID = 0,
                        MinPrice = null,
                        MaxPrice = null
                    };
                }

                ViewBag.Categories = await SelectListHelper.Categories();
                return View(input);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[ERROR] Home.Index: {ex.Message}");
                return View("Error", new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
            }
        }

        /// <summary>
        /// Tìm kiếm sản phẩm theo điều kiện lọc và trả về danh sách kết quả qua AJAX.
        /// Lưu điều kiện tìm kiếm vào session để duy trì trạng thái khi người dùng quay lại.
        /// </summary>
        /// <param name="input">Điều kiện tìm kiếm bao gồm từ khóa, loại hàng, nhà cung cấp, khoảng giá và phân trang.</param>
        /// <returns>Partial view danh sách sản phẩm phù hợp với điều kiện tìm kiếm.</returns>
        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            try
            {
                // Lưu điều kiện tìm kiếm vào Session
                ApplicationContext.SetSessionData(SEARCH_PRODUCT, input);

                var products = await CatalogDataService.ListProductsAsync(input);
                return View(products);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[ERROR] Home.Search: {ex.Message}");
                return Content("<div style='color:red;padding:20px;'>Có lỗi xảy ra khi tìm kiếm</div>");
            }
        }

        /// <summary>
        /// Hiển thị trang chi tiết của một sản phẩm, bao gồm thông tin sản phẩm,
        /// danh sách ảnh và các thuộc tính mở rộng.
        /// </summary>
        /// <param name="id">Mã sản phẩm cần xem chi tiết.</param>
        /// <returns>View chi tiết sản phẩm, hoặc chuyển hướng về trang chủ nếu không tìm thấy.</returns>
        public async Task<IActionResult> ProductDetail(int id)
        {
            try
            {
                var product = await CatalogDataService.GetProductAsync(id);
                if (product == null)
                    return RedirectToAction("Index");

                ViewBag.Photos = await CatalogDataService.ListPhotosAsync(id) ?? new List<ProductPhoto>();
                ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id) ?? new List<ProductAttribute>();

                return View(product);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[ERROR] Home.ProductDetail: {ex.Message}");
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Hiển thị trang lỗi chung của ứng dụng với thông tin request ID để hỗ trợ debug.
        /// Response không được cache.
        /// </summary>
        /// <returns>View trang lỗi với thông tin <see cref="ErrorViewModel"/>.</returns>
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
