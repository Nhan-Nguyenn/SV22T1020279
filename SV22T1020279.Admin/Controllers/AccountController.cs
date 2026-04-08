using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020279.Admin;
using SV22T1020279.BusinessLayers;

namespace SV22T1020279.Admin.Controllers
{
    /// <summary>
    /// Controller xử lý các chức năng liên quan đến tài khoản nhân viên trong Admin:
    /// đăng nhập, đăng xuất, đổi mật khẩu và xử lý truy cập bị từ chối.
    /// </summary>
    [Authorize]
    public class AccountController : Controller
    {
        /// <summary>
        /// Hiển thị trang đăng nhập cho nhân viên quản trị.
        /// </summary>
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            return View();
        }
        /// <summary>
        /// Xử lý yêu cầu đăng nhập của nhân viên. Xác thực tài khoản qua BusinessLayer,
        /// ghi thông tin vào cookie và chuyển hướng về trang chủ nếu thành công.
        /// </summary>
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Login(string username, string password)
        {
            try
            {
                // 1. Validate input từng field riêng
                if (string.IsNullOrWhiteSpace(username))
                    ModelState.AddModelError("username", "Vui lòng nhập email");
                else if (!System.Text.RegularExpressions.Regex.IsMatch(username.Trim(),
                         @"^[a-zA-Z0-9._%+\-]+@[a-zA-Z0-9.\-]+\.[a-zA-Z]{2,}$"))
                    ModelState.AddModelError("username", "Email không đúng định dạng");

                if (string.IsNullOrWhiteSpace(password))
                    ModelState.AddModelError("password", "Vui lòng nhập mật khẩu");

                if (!ModelState.IsValid)
                {
                    ViewBag.Username = username;
                    return View();
                }

                // 2. Xác thực tài khoản
                var userAccount = await SecurityDataService.AuthorizeAsync(username.Trim(), CryptHelper.HashMD5(password));

                // 3. Nếu sai tài khoản hoặc mật khẩu
                if (userAccount == null)
                {
                    ViewBag.Username = username;
                    ModelState.AddModelError("username", "Tài khoản không tồn tại hoặc mật khẩu không đúng");
                    return View();
                }

                // 4. Tạo dữ liệu lưu cookie
                var webUserData = new WebUserData()
                {
                    UserId = userAccount.UserId,
                    UserName = userAccount.UserName,
                    DisplayName = userAccount.DisplayName,
                    Email = userAccount.Email,
                    Photo = userAccount.Photo,

                    // ⚠️ DB của bạn dùng dấu ; (employee) hoặc , (bạn đang dùng)
                    Roles = userAccount.RoleNames
                                .Replace(";", ",")
                                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                                .ToList()
                };

                // 5. Ghi cookie đăng nhập
                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    webUserData.CreatePrincipal()
                );

                // 6. Redirect
                return RedirectToAction("Index", "Home");
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }
        public IActionResult Index()
        {
            return View();
        }
        /// <summary>
        /// Hiển thị trang đổi mật khẩu cho nhân viên đang đăng nhập.
        /// </summary>
        public IActionResult ChangePassword()
        {
            return View();
        }

        /// <summary>
        /// Xử lý yêu cầu đổi mật khẩu. Kiểm tra mật khẩu cũ, xác nhận mật khẩu mới
        /// và cập nhật vào cơ sở dữ liệu.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            try
            {
                // 1. Validate từng field riêng
                if (string.IsNullOrWhiteSpace(oldPassword))
                    ModelState.AddModelError("oldPassword", "Vui lòng nhập mật khẩu cũ");

                if (string.IsNullOrWhiteSpace(newPassword))
                    ModelState.AddModelError("newPassword", "Vui lòng nhập mật khẩu mới");

                if (string.IsNullOrWhiteSpace(confirmPassword))
                    ModelState.AddModelError("confirmPassword", "Vui lòng nhập xác nhận mật khẩu");
                else if (newPassword != confirmPassword)
                    ModelState.AddModelError("confirmPassword", "Mật khẩu xác nhận không khớp");

                if (!ModelState.IsValid)
                {
                    ViewBag.OldPassword = oldPassword;
                    ViewBag.NewPassword = newPassword;
                    ViewBag.ConfirmPassword = confirmPassword;
                    return View();
                }

                // 2. Lấy user hiện tại từ cookie
                var user = User.GetUserData();
                if (user == null)
                    return RedirectToAction("Login");

                // 3. Kiểm tra mật khẩu cũ
                bool isValid = await SecurityDataService.VerifyPasswordAsync(user.UserName!, CryptHelper.HashMD5(oldPassword));
                if (!isValid)
                {
                    ViewBag.OldPassword = oldPassword;
                    ViewBag.NewPassword = newPassword;
                    ViewBag.ConfirmPassword = confirmPassword;
                    ModelState.AddModelError("oldPassword", "Mật khẩu cũ không đúng");
                    return View();
                }

                // 4. Đổi mật khẩu
                bool result = await SecurityDataService.ChangePasswordAsync(user.UserName!, CryptHelper.HashMD5(newPassword));
                if (!result)
                {
                    ModelState.AddModelError("", "Đổi mật khẩu thất bại");
                    return View();
                }

                // 5. Thành công
                TempData["Success"] = "Đổi mật khẩu thành công!";
                return RedirectToAction("ChangePassword");
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }
        /// <summary>
        /// Xử lý đăng xuất: xóa session, xóa cookie xác thực và chuyển hướng về trang đăng nhập.
        /// </summary>
        public async Task<IActionResult> Logout()
        {
            try
            {
                User.GetUserData();

                HttpContext.Session.Clear();
                await HttpContext.SignOutAsync();
                return RedirectToAction("Login", "Account");
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Hiển thị trang thông báo khi tài khoản không có quyền truy cập chức năng yêu cầu.
        /// </summary>
        public IActionResult AccessDenied()
        {
            ViewBag.Title = "Tài khoản không đuoc phép truy cập chuc nang này";
            return View();
        }
    }
}
