using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020279.Admin;
using SV22T1020279.BusinessLayers;
using SV22T1020279.Models.Catalog;
using SV22T1020279.Models.Common;

namespace SV22T1020279.Admin.Controllers
{
    /// <summary>
    /// Controller quản lý mặt hàng trong Admin: xem danh sách, thêm/sửa/xóa mặt hàng,
    /// quản lý thuộc tính (Attribute) và ảnh (Photo) của mặt hàng.
    /// Yêu cầu quyền Administrator hoặc DataManager.
    /// </summary>
    [Authorize(Roles = $"{WebUserRoles.Administrator},{WebUserRoles.DataManager}")]
    public class ProductController : Controller
    {
        public const string SEARCH_PRODUCT = "SearchProduct";

        /// <summary>
        /// Trang quản lý mặt hàng
        /// </summary>
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(SEARCH_PRODUCT);

            if (input == null)
            {
                input = new ProductSearchInput()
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

            return View(input);
        }

        /// <summary>
        /// Tìm kiếm + phân trang
        /// </summary>
        public async Task<IActionResult> Search(ProductSearchInput input)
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
        /// Hiển thị form tạo mặt hàng mới.
        /// </summary>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung mặt hàng";

            var model = new Product()
            {
                ProductID = 0,
                IsSelling = true
            };

            return View("Edit", model);
        }


        /// <summary>
        /// Hiển thị form chỉnh sửa thông tin mặt hàng theo mã.
        /// </summary>
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                ViewBag.Title = "Cập nhật mặt hàng";

                var model = await CatalogDataService.GetProductAsync(id);
                if (model == null)
                    return RedirectToAction("Index");

                return View(model);
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Lưu dữ liệu mặt hàng (xử lý cho cả Create và Edit). Hỗ trợ upload ảnh đại diện.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SaveData(Product data, IFormFile? uploadPhoto)
        {
            try
            {
                ViewBag.Title = data.ProductID == 0 ? "Bổ sung mặt hàng" : "Cập nhật mặt hàng";

                if (string.IsNullOrWhiteSpace(data.ProductName))
                    ModelState.AddModelError(nameof(data.ProductName), "Tên mặt hàng không được bỏ trống");

                if (string.IsNullOrWhiteSpace(data.Unit))
                    ModelState.AddModelError(nameof(data.Unit), "Vui lòng nhập đơn vị tính");

                if (data.CategoryID == null || data.CategoryID <= 0)
                    ModelState.AddModelError(nameof(data.CategoryID), "Vui lòng chọn loại hàng");

                if (data.SupplierID == null || data.SupplierID <= 0)
                    ModelState.AddModelError(nameof(data.SupplierID), "Vui lòng chọn nhà cung cấp");

                if (data.Price <= 0)
                    ModelState.AddModelError(nameof(data.Price), "Giá phải > 0");

                if (!ModelState.IsValid)
                    return View("Edit", data);

                // Upload ảnh
                if (uploadPhoto != null)
                {
                    var fileName = $"{Guid.NewGuid()}{Path.GetExtension(uploadPhoto.FileName)}";
                    var path = Path.Combine(ApplicationContext.WWWRootPath, "images/products", fileName);

                    using (var stream = new FileStream(path, FileMode.Create))
                    {
                        await uploadPhoto.CopyToAsync(stream);
                    }

                    data.Photo = fileName;
                }

                if (string.IsNullOrEmpty(data.Photo))
                    data.Photo = "nophoto.png";

                if (data.ProductID == 0)
                {
                    await CatalogDataService.AddProductAsync(data);
                    PaginationSearchInput input = new PaginationSearchInput()
                    {
                        Page = 1,
                        PageSize = ApplicationContext.PageSize,
                        SearchValue = data.ProductName
                    };
                    ApplicationContext.SetSessionData(SEARCH_PRODUCT, input);
                    TempData["Success"] = $"Bổ sung mặt hàng \"{data.ProductName}\" thành công!";
                }
                else
                {
                    await CatalogDataService.UpdateProductAsync(data);
                    TempData["Success"] = $"Cập nhật mặt hàng \"{data.ProductName}\" thành công!";
                }

                return RedirectToAction("Index");
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Xóa mặt hàng. GET: hiển thị xác nhận. POST: thực hiện xóa.
        /// </summary>
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                if (Request.Method == "POST")
                {
                    bool result = await CatalogDataService.DeleteProductAsync(id);
                    TempData[result ? "Success" : "Error"] = result
                        ? "Xóa mặt hàng thành công!"
                        : "Không thể xóa mặt hàng vì đang có dữ liệu liên quan!";
                    return RedirectToAction("Index");
                }

                var model = await CatalogDataService.GetProductAsync(id);
                if (model == null)
                    return RedirectToAction("Index");

                bool allowDelete = !(await CatalogDataService.IsUsedProductAsync(id));
                ViewBag.AllowDelete = allowDelete;

                return View(model);
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Hiển thị form tạo thuộc tính mới cho mặt hàng.
        /// </summary>
        public IActionResult CreateAttribute(int id)
        {
            var model = new ProductAttribute() { ProductID = id, AttributeID = 0 };
            return View("EditAttribute", model);
        }

        /// <summary>
        /// Hiển thị form chỉnh sửa thuộc tính của mặt hàng.
        /// </summary>
        public async Task<IActionResult> EditAttribute(int id, long attributeId)
        {
            try
            {
                var model = await CatalogDataService.GetAttributeAsync(attributeId);
                if (model == null) return RedirectToAction("Edit", new { id = id });
                return View(model);
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Lưu thuộc tính mặt hàng (xử lý cho cả tạo mới và cập nhật).
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SaveAttribute(ProductAttribute data)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(data.AttributeName))
                    ModelState.AddModelError(nameof(data.AttributeName), "Vui lòng nhập tên thuộc tính");
                if (string.IsNullOrWhiteSpace(data.AttributeValue))
                    ModelState.AddModelError(nameof(data.AttributeValue), "Vui lòng nhập giá trị");

                if (!ModelState.IsValid)
                    return View("EditAttribute", data);

                if (data.AttributeID == 0)
                {
                    await CatalogDataService.AddAttributeAsync(data);
                    TempData["Success"] = "Bổ sung thuộc tính thành công!";
                }
                else
                {
                    await CatalogDataService.UpdateAttributeAsync(data);
                    TempData["Success"] = "Cập nhật thuộc tính thành công!";
                }

                return RedirectToAction("Edit", new { id = data.ProductID });
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Xóa thuộc tính của mặt hàng và quay lại trang chỉnh sửa mặt hàng.
        /// </summary>
        public async Task<IActionResult> DeleteAttribute(int id, long attributeId)
        {
            try
            {
                bool result = await CatalogDataService.DeleteAttributeAsync(attributeId);
                TempData[result ? "Success" : "Error"] = result ? "Xóa thuộc tính thành công!" : "Xóa thuộc tính thất bại!";
                return RedirectToAction("Edit", new { id = id });
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Hiển thị form tạo ảnh mới cho mặt hàng.
        /// </summary>
        public IActionResult CreatePhoto(int id)
        {
            var model = new ProductPhoto() { ProductID = id, PhotoID = 0, IsHidden = false };
            return View("EditPhoto", model);
        }

        /// <summary>
        /// Hiển thị form chỉnh sửa ảnh của mặt hàng.
        /// </summary>
        public async Task<IActionResult> EditPhoto(int id, long photoId)
        {
            try
            {
                var model = await CatalogDataService.GetPhotoAsync(photoId);
                if (model == null) return RedirectToAction("Edit", new { id = id });
                return View(model);
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Lưu ảnh mặt hàng (xử lý cho cả tạo mới và cập nhật). Hỗ trợ upload file ảnh.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SavePhoto(ProductPhoto data, IFormFile? uploadPhoto)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(data.Description)) data.Description = "";

                if (uploadPhoto != null)
                {
                    var ext = Path.GetExtension(uploadPhoto.FileName).ToLower();
                    if (!new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" }.Contains(ext))
                        ModelState.AddModelError(nameof(data.Photo), "Chỉ chấp nhận file ảnh JPG, PNG, GIF, WEBP");
                    else
                    {
                        var fileName = $"{Guid.NewGuid()}{ext}";
                        var path = Path.Combine(ApplicationContext.WWWRootPath, "images/products", fileName);
                        using (var stream = new FileStream(path, FileMode.Create))
                        {
                            await uploadPhoto.CopyToAsync(stream);
                        }
                        data.Photo = fileName;
                    }
                }

                if (string.IsNullOrEmpty(data.Photo))
                    ModelState.AddModelError(nameof(data.Photo), "Vui lòng chọn ảnh");

                if (data.DisplayOrder <= 0)
                    ModelState.AddModelError(nameof(data.DisplayOrder), "Thứ tự hiển thị phải lớn hơn 0");

                if (!ModelState.IsValid) return View("EditPhoto", data);

                if (data.PhotoID == 0)
                {
                    await CatalogDataService.AddPhotoAsync(data);
                    TempData["Success"] = "Bổ sung ảnh thành công!";
                }
                else
                {
                    await CatalogDataService.UpdatePhotoAsync(data);
                    TempData["Success"] = "Cập nhật ảnh thành công!";
                }

                return RedirectToAction("Edit", new { id = data.ProductID });
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Xóa ảnh của mặt hàng và quay lại trang chỉnh sửa mặt hàng.
        /// </summary>
        public async Task<IActionResult> DeletePhoto(int id, long photoId)
        {
            try
            {
                bool result = await CatalogDataService.DeletePhotoAsync(photoId);
                TempData[result ? "Success" : "Error"] = result ? "Xóa ảnh thành công!" : "Xóa ảnh thất bại!";
                return RedirectToAction("Edit", new { id = id });
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }

    }
}
