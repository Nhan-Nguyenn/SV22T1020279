using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020279.Admin;
using SV22T1020279.BusinessLayers;
using SV22T1020279.Models.Common;
using SV22T1020279.Models.HR;

namespace SV22T1020279.Admin.Controllers
{
    /// <summary>
    /// Quản lý nhân viên
    /// </summary>
    [Authorize(Roles = $"{WebUserRoles.Administrator}")]
    public class EmployeeController : Controller
    {
        public const string SEARCH_EMPLOYEE = "SearchEmployee";
        // 1. Khai báo biến _logger
        private readonly ILogger<EmployeeController> _logger;

        // 2. Tạo Constructor để ASP.NET Core tự động "tiêm" dịch vụ Log vào
        public EmployeeController(ILogger<EmployeeController> logger)
        {
            _logger = logger;
        }
        /// <summary>
        /// Hiển thị trang danh sách nhân viên với điều kiện tìm kiếm từ session.
        /// </summary>
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(SEARCH_EMPLOYEE);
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
        /// Tìm kiếm và trả về kết quả phân trang
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            try
            {
                //Tìm kiếm
                var result = await HRDataService.ListEmployeesAsync(input);

                //Lưu lại điều kiện tìm kiếm vào session
                ApplicationContext.SetSessionData(SEARCH_EMPLOYEE, input);

                //Trả về kết quả cho view
                return View(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tìm kiếm nhân viên");
                return RedirectToAction("Error", "Home");
            }
        }

        /// <summary>
        /// Hiển thị form tạo nhân viên mới.
        /// </summary>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung nhân viên";
            var model = new Employee()
            {
                EmployeeID = 0,
                IsWorking = true
            };
            return View("Edit", model);
        }

        /// <summary>
        /// Hiển thị form chỉnh sửa thông tin nhân viên theo mã.
        /// </summary>
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                ViewBag.Title = "Cập nhật thông tin nhân viên";
                var model = await HRDataService.GetEmployeeAsync(id);
                if (model == null)
                    return RedirectToAction("Index");

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải thông tin nhân viên. EmployeeID: {EmployeeID}", id);
                return RedirectToAction("Error", "Home");
            }
        }

        /// <summary>
        /// Lưu dữ liệu nhân viên (xử lý cho cả Create và Edit).
        /// Hỗ trợ upload ảnh đại diện. Ghi log lỗi nếu có exception.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SaveData(Employee data, IFormFile? uploadPhoto)
        {
            try
            {
                ViewBag.Title = data.EmployeeID == 0 ? "Bổ sung nhân viên" : "Cập nhật thông tin nhân viên";

                //Kiểm tra dữ liệu đầu vào: FullName và Email là bắt buộc, Email chưa được sử dụng bởi nhân viên khác
                if (string.IsNullOrWhiteSpace(data.FullName))
                    ModelState.AddModelError(nameof(data.FullName), "Vui lòng nhập họ tên nhân viên");

                if (string.IsNullOrWhiteSpace(data.Email))
                    ModelState.AddModelError(nameof(data.Email), "Vui lòng nhập email nhân viên");
                else if (!await HRDataService.ValidateEmployeeEmailAsync(data.Email, data.EmployeeID))
                    ModelState.AddModelError(nameof(data.Email), "Email đã được sử dụng bởi nhân viên khác");

                if (!ModelState.IsValid)
                    return View("Edit", data);

                //Xử lý upload ảnh
                if (uploadPhoto != null)
                {
                    var fileName = $"{Guid.NewGuid()}{Path.GetExtension(uploadPhoto.FileName)}";
                    var filePath = Path.Combine(ApplicationContext.WWWRootPath, "images/employees", fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await uploadPhoto.CopyToAsync(stream);
                    }
                    data.Photo = fileName;
                }

                //Tiền xử lý dữ liệu trước khi lưu vào database
                if (string.IsNullOrEmpty(data.Address)) data.Address = "";
                if (string.IsNullOrEmpty(data.Phone)) data.Phone = "";
                if (string.IsNullOrEmpty(data.Photo)) data.Photo = "nophoto.png";

                //Lưu dữ liệu vào database (bổ sung hoặc cập nhật)
                if (data.EmployeeID == 0)
                {
                    await HRDataService.AddEmployeeAsync(data);
                    PaginationSearchInput input = new PaginationSearchInput()
                    {
                        Page = 1,
                        PageSize = ApplicationContext.PageSize,
                        SearchValue = data.FullName
                    };
                    ApplicationContext.SetSessionData(SEARCH_EMPLOYEE, input);
                    TempData["Success"] = $"Bổ sung nhân viên \"{data.FullName}\" thành công!";
                }
                else
                {
                    await HRDataService.UpdateEmployeeAsync(data);
                    TempData["Success"] = $"Cập nhật nhân viên \"{data.FullName}\" thành công!";
                }
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                // Ghi log lỗi căn cứ vào ex.Message và ex.StackTrace
                // LogError sẽ tự động ghi lại ex.Message và ex.StackTrace vào cửa sổ Console hoặc file log (tùy cấu hình)
                _logger.LogError(ex, "Lỗi khi lưu dữ liệu nhân viên. EmployeeID: {EmployeeID}, Email: {Email}", data.EmployeeID, data.Email);
                ModelState.AddModelError(string.Empty, "Hệ thống đang bận hoặc dữ liệu không hợp lệ. Vui lòng kiểm tra dữ liệu hoặc thử lại sau");
                return View("Edit", data);
            }
        }

        /// <summary>
        /// Xóa nhân viên. GET: hiển thị xác nhận. POST: thực hiện xóa.
        /// </summary>
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                if (Request.Method == "POST")
                {
                    await HRDataService.DeleteEmployeeAsync(id);
                    return RedirectToAction("Index");
                }

                var model = await HRDataService.GetEmployeeAsync(id);
                if (model == null)
                    return RedirectToAction("Index");

                bool allowDelete = !(await HRDataService.IsUsedEmployeeAsync(id));
                ViewBag.AllowDelete = allowDelete;

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa nhân viên. EmployeeID: {EmployeeID}", id);
                return RedirectToAction("Error", "Home");
            }
        }

        /// <summary>
        /// Xử lý cập nhật danh sách vai trò của nhân viên (POST).
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> ChangeRole(int id, List<string> roles)
        {
            try
            {
                var employee = await HRDataService.GetEmployeeAsync(id);
                if (employee == null)
                    return RedirectToAction("Index");

                // Ghép role thành chuỗi
                string roleNames = string.Join(",", roles ?? new List<string>());

                await HRDataService.UpdateEmployeeRolesAsync(employee.Email, roleNames);
                TempData["Success"] = $"Cập nhật vai trò cho nhân viên \"{employee.FullName}\" thành công!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật vai trò nhân viên. EmployeeID: {EmployeeID}", id);
                return RedirectToAction("Error", "Home");
            }
        }

        /// <summary>
        /// Hiển thị form phân quyền vai trò cho nhân viên (GET).
        /// </summary>
        public async Task<IActionResult> ChangeRole(int id)
        {
            try
            {
                var model = await HRDataService.GetEmployeeAsync(id);
                if (model == null)
                    return RedirectToAction("Index");

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải form phân quyền nhân viên. EmployeeID: {EmployeeID}", id);
                return RedirectToAction("Error", "Home");
            }
        }

        /// <summary>
        /// Hiển thị form đổi mật khẩu nhân viên (GET).
        /// </summary>
        public async Task<IActionResult> ChangePassword(int id)
        {
            try
            {
                var model = await HRDataService.GetEmployeeAsync(id);
                if (model == null)
                    return RedirectToAction("Index");

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải form đổi mật khẩu nhân viên. EmployeeID: {EmployeeID}", id);
                return RedirectToAction("Error", "Home");
            }
        }

        /// <summary>
        /// Xử lý yêu cầu đổi mật khẩu nhân viên (POST). Kiểm tra mật khẩu cũ và xác nhận mật khẩu mới.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> ChangePassword(int id, string oldPassword, string password, string confirmPassword)
        {
            try
            {
                var employee = await HRDataService.GetEmployeeAsync(id);
                if (employee == null)
                    return RedirectToAction("Index");

                if (string.IsNullOrWhiteSpace(password))
                    ModelState.AddModelError("password", "Vui lòng nhập mật khẩu mới");

                if (password != confirmPassword)
                    ModelState.AddModelError("confirmPassword", "Mật khẩu xác nhận không khớp");

                // Chỉ kiểm tra mật khẩu cũ nếu nhân viên đã có mật khẩu
                bool hasPassword = !string.IsNullOrEmpty(employee.Password);
                if (hasPassword)
                {
                    if (string.IsNullOrWhiteSpace(oldPassword))
                    {
                        // đã add lỗi ở trên rồi
                    }
                    else
                    {
                        bool valid = await HRDataService.VerifyEmployeePasswordAsync(employee.Email, CryptHelper.HashMD5(oldPassword));
                        if (!valid)
                            ModelState.AddModelError("oldPassword", "Mật khẩu cũ không đúng");
                    }
                }

                if (!ModelState.IsValid)
                    return View(employee);

                await HRDataService.ChangeEmployeePasswordAsync(employee.Email, CryptHelper.HashMD5(password));
                TempData["Success"] = $"Đổi mật khẩu cho nhân viên \"{employee.FullName}\" thành công!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đổi mật khẩu nhân viên. EmployeeID: {EmployeeID}", id);
                return RedirectToAction("Error", "Home");
            }
        }
    }
}