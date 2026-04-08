using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020279.BusinessLayers;
using SV22T1020279.Models;
using SV22T1020279.Models.Partner;

namespace SV22T1020279.Shop.Controllers
{
    /// <summary>
    /// Controller xử lý các chức năng liên quan đến tài khoản khách hàng:
    /// đăng nhập, đăng xuất, đăng ký, xem/cập nhật hồ sơ và đổi mật khẩu.
    /// </summary>
    [Authorize]
    public class AccountController : Controller
    {
        /// <summary>
        /// Hiển thị trang đăng nhập. Nếu người dùng đã đăng nhập thì chuyển hướng về trang chủ.
        /// </summary>
        /// <returns>View trang đăng nhập hoặc chuyển hướng về trang chủ.</returns>
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");
            return View();
        }

        /// <summary>
        /// Xử lý yêu cầu đăng nhập của khách hàng. Kiểm tra email, mật khẩu và trạng thái tài khoản.
        /// Nếu hợp lệ, ghi thông tin vào cookie xác thực và chuyển hướng về trang chủ.
        /// </summary>
        /// <param name="email">Địa chỉ email đăng nhập của khách hàng.</param>
        /// <param name="password">Mật khẩu đăng nhập (dạng văn bản thường, sẽ được băm MD5 để so sánh).</param>
        /// <returns>Chuyển hướng về trang chủ nếu thành công; trả về View với lỗi nếu thất bại.</returns>
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Login(string email, string password)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(email))
                    ModelState.AddModelError("email", "Vui lòng nhập email");
                if (string.IsNullOrWhiteSpace(password))
                    ModelState.AddModelError("password", "Vui lòng nhập mật khẩu");

                if (!ModelState.IsValid)
                    return View();

                var customer = await PartnerDataService.GetCustomerByEmailAsync(email.Trim());
                if (customer == null)
                {
                    ModelState.AddModelError("email", "Email không tồn tại");
                    return View();
                }

                if (customer.Password != CryptHelper.HashMD5(password))
                {
                    ModelState.AddModelError("password", "Mật khẩu không đúng");
                    return View();
                }

                if (customer.IsLocked)
                {
                    ModelState.AddModelError("", "Tài khoản đã bị khóa. Vui lòng liên hệ hỗ trợ");
                    return View();
                }

                var userData = new CustomerUserData
                {
                    UserId = customer.CustomerID.ToString(),
                    UserName = customer.Email,
                    DisplayName = customer.CustomerName,
                    Email = customer.Email,
                    Photo = customer.Photo ?? ""
                };

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    userData.CreatePrincipal()
                );

                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[ERROR] Login: {ex.Message}");
                ModelState.AddModelError("", "Có lỗi xảy ra. Vui lòng thử lại.");
                return View();
            }
        }

        /// <summary>
        /// Hiển thị trang đăng ký tài khoản mới. Nếu đã đăng nhập thì chuyển hướng về trang chủ.
        /// </summary>
        /// <returns>View trang đăng ký với model Customer rỗng, hoặc chuyển hướng về trang chủ.</returns>
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");
            return View(new Customer());
        }

        /// <summary>
        /// Xử lý yêu cầu đăng ký tài khoản mới. Kiểm tra tính hợp lệ của dữ liệu,
        /// tạo tài khoản và tự động đăng nhập sau khi đăng ký thành công.
        /// </summary>
        /// <param name="model">Thông tin khách hàng cần đăng ký.</param>
        /// <param name="confirmPassword">Mật khẩu xác nhận, phải trùng với <c>model.Password</c>.</param>
        /// <returns>Chuyển hướng về trang chủ nếu thành công; trả về View với lỗi nếu thất bại.</returns>
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Register(Customer model, string confirmPassword)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(model.CustomerName))
                    ModelState.AddModelError(nameof(model.CustomerName), "Vui lòng nhập họ tên");

                if (string.IsNullOrWhiteSpace(model.Email))
                    ModelState.AddModelError(nameof(model.Email), "Vui lòng nhập email");
                else if (!IsValidEmail(model.Email))
                    ModelState.AddModelError(nameof(model.Email), "Email không đúng định dạng (ví dụ: example@gmail.com)");
                else if (!await PartnerDataService.ValidateCustomerEmailAsync(model.Email, 0))
                    ModelState.AddModelError(nameof(model.Email), "Email này đã được sử dụng bởi tài khoản khác");

                if (string.IsNullOrWhiteSpace(model.Password))
                    ModelState.AddModelError(nameof(model.Password), "Vui lòng nhập mật khẩu");
                else if (model.Password.Length < 6)
                    ModelState.AddModelError(nameof(model.Password), "Mật khẩu phải có ít nhất 6 ký tự");
                else if (model.Password != confirmPassword)
                    ModelState.AddModelError("confirmPassword", "Mật khẩu xác nhận không khớp");

                if (!string.IsNullOrWhiteSpace(model.Phone) && !IsValidPhone(model.Phone))
                    ModelState.AddModelError(nameof(model.Phone), "Số điện thoại không đúng định dạng (ví dụ: 0912345678)");

                if (!ModelState.IsValid)
                    return View(model);

                model.Password = CryptHelper.HashMD5(model.Password!);
                model.ContactName = model.CustomerName;
                model.IsLocked = false;
                model.Address = model.Address ?? "";
                model.Phone = model.Phone ?? "";

                int customerId = await PartnerDataService.AddCustomerAsync(model);
                if (customerId <= 0)
                {
                    ModelState.AddModelError("", "Đăng ký thất bại. Vui lòng thử lại.");
                    return View(model);
                }

                // Tự động đăng nhập sau khi đăng ký
                var userData = new CustomerUserData
                {
                    UserId = customerId.ToString(),
                    UserName = model.Email,
                    DisplayName = model.CustomerName,
                    Email = model.Email,
                    Photo = ""
                };

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    userData.CreatePrincipal()
                );

                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[ERROR] Register: {ex.Message}");
                ModelState.AddModelError("", "Có lỗi xảy ra. Vui lòng thử lại.");
                return View(model);
            }
        }

        /// <summary>
        /// Xử lý đăng xuất: xóa toàn bộ session và cookie xác thực,
        /// sau đó chuyển hướng về trang đăng nhập.
        /// </summary>
        /// <returns>Chuyển hướng về trang đăng nhập.</returns>
        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        /// <summary>
        /// Hiển thị trang hồ sơ cá nhân của khách hàng đang đăng nhập.
        /// </summary>
        /// <returns>View hồ sơ với thông tin khách hàng hiện tại, hoặc chuyển hướng nếu không hợp lệ.</returns>
        public async Task<IActionResult> Profile()
        {
            try
            {
                var userData = User.GetCustomerData();
                if (userData == null || !int.TryParse(userData.UserId, out int customerId))
                    return RedirectToAction("Login");

                var customer = await PartnerDataService.GetCustomerAsync(customerId);
                if (customer == null) return RedirectToAction("Logout");

                return View(customer);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[ERROR] Profile: {ex.Message}");
                return RedirectToAction("Error", "Home");
            }
        }

        /// <summary>
        /// Xử lý yêu cầu cập nhật hồ sơ cá nhân của khách hàng.
        /// Hỗ trợ upload ảnh đại diện mới (JPG, PNG, GIF, tối đa 2MB).
        /// Sau khi cập nhật thành công, làm mới cookie xác thực với thông tin mới.
        /// </summary>
        /// <param name="model">Thông tin khách hàng cần cập nhật.</param>
        /// <param name="photoFile">File ảnh đại diện mới (tùy chọn).</param>
        /// <returns>Chuyển hướng về trang hồ sơ nếu thành công; trả về View với lỗi nếu thất bại.</returns>
        [HttpPost]
        public async Task<IActionResult> Profile(Customer model, IFormFile? photoFile)
        {
            try
            {
                var userData = User.GetCustomerData();
                if (userData == null || !int.TryParse(userData.UserId, out int customerId))
                    return RedirectToAction("Login");

                model.CustomerID = customerId;

                if (string.IsNullOrWhiteSpace(model.CustomerName))
                    ModelState.AddModelError(nameof(model.CustomerName), "Vui lòng nhập họ tên");

                if (string.IsNullOrWhiteSpace(model.Email))
                    ModelState.AddModelError(nameof(model.Email), "Vui lòng nhập email");
                else if (!IsValidEmail(model.Email))
                    ModelState.AddModelError(nameof(model.Email), "Email không đúng định dạng");
                else if (!await PartnerDataService.ValidateCustomerEmailAsync(model.Email, model.CustomerID))
                    ModelState.AddModelError(nameof(model.Email), "Email này đã được sử dụng bởi tài khoản khác");

                if (!string.IsNullOrWhiteSpace(model.Phone) && !IsValidPhone(model.Phone))
                    ModelState.AddModelError(nameof(model.Phone), "Số điện thoại không đúng định dạng (ví dụ: 0912345678)");

                if (!ModelState.IsValid)
                    return View(model);

                var oldData = await PartnerDataService.GetCustomerAsync(model.CustomerID);
                if (oldData == null) return RedirectToAction("Logout");

                model.Password = oldData.Password;
                model.ContactName = model.CustomerName;
                model.IsLocked = oldData.IsLocked;

                if (photoFile != null && photoFile.Length > 0)
                {
                    var ext = Path.GetExtension(photoFile.FileName).ToLower();
                    if (!new[] { ".jpg", ".jpeg", ".png", ".gif" }.Contains(ext))
                    {
                        ModelState.AddModelError("", "Chỉ chấp nhận file ảnh JPG, PNG, GIF");
                        return View(model);
                    }
                    if (photoFile.Length > 2 * 1024 * 1024)
                    {
                        ModelState.AddModelError("", "Kích thước file không được vượt quá 2MB");
                        return View(model);
                    }

                    var fileName = $"{Guid.NewGuid()}{ext}";
                    var uploadPath = Path.Combine(ApplicationContext.WWWRootPath, "images", "customers");
                    Directory.CreateDirectory(uploadPath);
                    using var stream = new FileStream(Path.Combine(uploadPath, fileName), FileMode.Create);
                    await photoFile.CopyToAsync(stream);
                    model.Photo = fileName;
                }
                else
                {
                    model.Photo = oldData.Photo;
                }

                await PartnerDataService.UpdateCustomerAsync(model);

                // Cập nhật lại cookie với thông tin mới
                var newUserData = new CustomerUserData
                {
                    UserId = model.CustomerID.ToString(),
                    UserName = model.Email,
                    DisplayName = model.CustomerName,
                    Email = model.Email,
                    Photo = model.Photo ?? ""
                };
                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    newUserData.CreatePrincipal()
                );

                TempData["Success"] = "Cập nhật thông tin thành công";
                return RedirectToAction("Profile");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[ERROR] Profile POST: {ex.Message}");
                return RedirectToAction("Error", "Home");
            }
        }

        /// <summary>
        /// Hiển thị trang đổi mật khẩu cho khách hàng đang đăng nhập.
        /// </summary>
        /// <returns>View trang đổi mật khẩu.</returns>
        public IActionResult ChangePassword()
        {
            return View();
        }

        /// <summary>
        /// Xử lý yêu cầu đổi mật khẩu. Kiểm tra mật khẩu cũ, độ dài mật khẩu mới
        /// và xác nhận mật khẩu trước khi cập nhật.
        /// </summary>
        /// <param name="oldPassword">Mật khẩu hiện tại của khách hàng.</param>
        /// <param name="newPassword">Mật khẩu mới muốn đặt (tối thiểu 6 ký tự).</param>
        /// <param name="confirmPassword">Xác nhận mật khẩu mới, phải trùng với <paramref name="newPassword"/>.</param>
        /// <returns>Chuyển hướng về trang đổi mật khẩu với thông báo thành công, hoặc View với lỗi.</returns>
        [HttpPost]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(oldPassword))
                    ModelState.AddModelError("oldPassword", "Vui lòng nhập mật khẩu cũ");

                if (string.IsNullOrWhiteSpace(newPassword))
                    ModelState.AddModelError("newPassword", "Vui lòng nhập mật khẩu mới");
                else if (newPassword.Length < 6)
                    ModelState.AddModelError("newPassword", "Mật khẩu mới phải có ít nhất 6 ký tự");

                if (newPassword != confirmPassword)
                    ModelState.AddModelError("confirmPassword", "Mật khẩu xác nhận không khớp");

                if (!ModelState.IsValid)
                    return View();

                var userData = User.GetCustomerData();
                if (userData == null || !int.TryParse(userData.UserId, out int customerId))
                    return RedirectToAction("Login");

                var customer = await PartnerDataService.GetCustomerAsync(customerId);
                if (customer == null) return RedirectToAction("Logout");

                if (customer.Password != CryptHelper.HashMD5(oldPassword))
                {
                    ModelState.AddModelError("oldPassword", "Mật khẩu cũ không đúng");
                    return View();
                }

                await PartnerDataService.ChangeCustomerPasswordAsync(customer.Email, CryptHelper.HashMD5(newPassword));
                TempData["Success"] = "Đổi mật khẩu thành công";
                return RedirectToAction("ChangePassword");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[ERROR] ChangePassword: {ex.Message}");
                return RedirectToAction("Error", "Home");
            }
        }

        /// <summary>
        /// Kiểm tra tính hợp lệ của địa chỉ email: đúng định dạng và thuộc danh sách
        /// các tên miền email được chấp nhận (Gmail, Yahoo, Outlook, iCloud, v.v.).
        /// </summary>
        /// <param name="email">Địa chỉ email cần kiểm tra.</param>
        /// <returns><c>true</c> nếu email hợp lệ và thuộc tên miền được chấp nhận; ngược lại <c>false</c>.</returns>
        private static bool IsValidPhone(string phone)
        {
            if (string.IsNullOrWhiteSpace(phone)) return true;
            return System.Text.RegularExpressions.Regex.IsMatch(phone.Trim(),
                @"^(0|\+84)(3[2-9]|5[6-9]|7[0|6-9]|8[0-9]|9[0-9])[0-9]{7}$");
        }

        private static bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;
            try
            {
                var regex = new System.Text.RegularExpressions.Regex(
                    @"^[a-zA-Z0-9._%+\-]+@[a-zA-Z0-9.\-]+\.[a-zA-Z]{2,}$");
                if (!regex.IsMatch(email)) return false;
                string domain = email.Split('@')[1].ToLower();
                var allowed = new[] { "gmail.com", "googlemail.com", "yahoo.com", "yahoo.com.vn",
                    "outlook.com", "hotmail.com", "live.com", "icloud.com", "me.com",
                    "edu.vn", "husc.edu.vn", "hue.edu.vn", "protonmail.com", "proton.me" };
                return allowed.Contains(domain);
            }
            catch { return false; }
        }
    }
}
