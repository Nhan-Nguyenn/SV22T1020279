using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020279.Admin;
using SV22T1020279.Models.Common;
using SV22T1020279.Models.Partner;
using System.Threading.Tasks;

namespace SV22T1020279.Admin.Controllers
{
    [Authorize(Roles = $"{WebUserRoles.Administrator},{WebUserRoles.DataManager}")]
    public class SupplierController : Controller
    {
        public const string SEARCH_SUPPLIER = "SearchSupplier";

        /// <summary>
        /// Nhập đầu vào tìm kiếm
        /// </summary>
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(SEARCH_SUPPLIER);
            if (input == null)
            {
                input = new PaginationSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = ""
                };
            }
            return View(input);
        }
        /// <summary>
        /// Tìm kiếm và phân trang
        /// </summary>
        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            try
            {
                var result = await PartnerDataService.ListSuppliersAsync(input);

                ApplicationContext.SetSessionData(SEARCH_SUPPLIER, input);

                return View(result);
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }
        public IActionResult Create()
        {
            ViewBag.Title = "Thêm nhà cung cấp";
            var model = new Supplier()
            {
                SupplierID = 0
            };
            return View("Edit", model);
        }
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                ViewBag.Title = "Cập nhật thông tin nhà cung cấp";
                var model = await PartnerDataService.GetSupplierAsync(id);
                if(model == null)
                    return RedirectToAction("Index");
                return View(model);
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }

        [HttpPost]
        public async Task<IActionResult> SaveData(Supplier data)
        {
            try
            {
                ViewBag.Title = data.SupplierID == 0 ? "Thêm nhà cung cấp" : "Cập nhật thông tin nhà cung cấp";

                if (string.IsNullOrWhiteSpace(data.SupplierName))
                    ModelState.AddModelError(nameof(data.SupplierName), "Vui lòng nhập tên nhà cung cấp");

                if (string.IsNullOrWhiteSpace(data.Province))
                    ModelState.AddModelError(nameof(data.Province), "Vui lòng chọn Tỉnh/Thành phố");

                if (!string.IsNullOrWhiteSpace(data.Email))
                {
                    bool isValidEmail = await PartnerDataService.ValidateSupplierEmailAsync(data.Email, data.SupplierID);
                    if (!isValidEmail)
                        ModelState.AddModelError(nameof(data.Email), "Email này đã được sử dụng bởi nhà cung cấp khác");
                }

                if (string.IsNullOrWhiteSpace(data.ContactName)) data.ContactName = "";
                if (string.IsNullOrWhiteSpace(data.Phone)) data.Phone = "";
                if (string.IsNullOrWhiteSpace(data.Address)) data.Address = "";
                if (string.IsNullOrWhiteSpace(data.Email)) data.Email = "";

                if (!ModelState.IsValid)
                {
                    return View("Edit", data);
                }

                if (data.SupplierID == 0)
                {
                    await PartnerDataService.AddSupplierAsync(data);
                    PaginationSearchInput input = new PaginationSearchInput()
                    {
                        Page = 1,
                        PageSize = ApplicationContext.PageSize,
                        SearchValue = data.SupplierName
                    };
                    ApplicationContext.SetSessionData(SEARCH_SUPPLIER, input);
                    TempData["Success"] = $"Bổ sung nhà cung cấp \"{data.SupplierName}\" thành công!";
                }
                else
                {
                    await PartnerDataService.UpdateSupplierAsync(data);
                    TempData["Success"] = $"Cập nhật nhà cung cấp \"{data.SupplierName}\" thành công!";
                }
                return RedirectToAction("Index");
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                if (Request.Method == "POST")
                {
                    await PartnerDataService.DeleteSupplierAsync(id);
                    return RedirectToAction("Index");
                }

                var model = await PartnerDataService.GetSupplierAsync(id);
                if (model == null)
                    return RedirectToAction("Index");

                bool allowDelete = !(await PartnerDataService.IsUsedSupplierAsync(id));
                ViewBag.AllowDelete = allowDelete;

                return View(model);
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }

    }
}
