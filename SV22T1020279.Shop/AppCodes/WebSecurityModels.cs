using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;

namespace SV22T1020279.Shop
{
    /// <summary>
    /// Lớp chứa thông tin của khách hàng đã đăng nhập, được lưu trữ trong cookie xác thực.
    /// Dùng để truyền tải danh tính người dùng qua các yêu cầu HTTP.
    /// </summary>
    public class CustomerUserData
    {
        /// <summary>
        /// Mã định danh duy nhất của khách hàng (CustomerID dạng chuỗi).
        /// </summary>
        public string UserId { get; set; } = "";

        /// <summary>
        /// Tên đăng nhập của khách hàng (thường là địa chỉ email).
        /// </summary>
        public string UserName { get; set; } = "";

        /// <summary>
        /// Tên hiển thị của khách hàng (họ và tên đầy đủ).
        /// </summary>
        public string DisplayName { get; set; } = "";

        /// <summary>
        /// Địa chỉ email của khách hàng.
        /// </summary>
        public string Email { get; set; } = "";

        /// <summary>
        /// Tên file ảnh đại diện của khách hàng.
        /// </summary>
        public string Photo { get; set; } = "";

        /// <summary>
        /// Danh sách các claim được tạo từ thông tin khách hàng,
        /// dùng để ghi vào ClaimsIdentity khi đăng nhập.
        /// </summary>
        private List<Claim> Claims => new List<Claim>
        {
            new Claim(nameof(UserId), UserId),
            new Claim(nameof(UserName), UserName),
            new Claim(nameof(DisplayName), DisplayName),
            new Claim(nameof(Email), Email),
            new Claim(nameof(Photo), Photo),
        };

        /// <summary>
        /// Tạo đối tượng <see cref="ClaimsPrincipal"/> từ thông tin khách hàng hiện tại,
        /// sử dụng scheme xác thực Cookie mặc định. Dùng để ghi vào cookie khi đăng nhập.
        /// </summary>
        /// <returns>Đối tượng <see cref="ClaimsPrincipal"/> đại diện cho khách hàng đã đăng nhập.</returns>
        public ClaimsPrincipal CreatePrincipal()
        {
            var identity = new ClaimsIdentity(Claims, CookieAuthenticationDefaults.AuthenticationScheme);
            return new ClaimsPrincipal(identity);
        }
    }

    /// <summary>
    /// Lớp extension cung cấp phương thức mở rộng cho <see cref="ClaimsPrincipal"/>
    /// để đọc thông tin khách hàng từ cookie xác thực.
    /// </summary>
    public static class CustomerUserExtensions
    {
        /// <summary>
        /// Đọc và giải mã thông tin khách hàng từ <see cref="ClaimsPrincipal"/> hiện tại.
        /// </summary>
        /// <param name="principal">Đối tượng <see cref="ClaimsPrincipal"/> của người dùng đang đăng nhập.</param>
        /// <returns>
        /// Đối tượng <see cref="CustomerUserData"/> chứa thông tin khách hàng nếu đã xác thực;
        /// ngược lại trả về <c>null</c>.
        /// </returns>
        public static CustomerUserData? GetCustomerData(this ClaimsPrincipal principal)
        {
            try
            {
                if (principal == null || principal.Identity == null || !principal.Identity.IsAuthenticated)
                    return null;

                return new CustomerUserData
                {
                    UserId = principal.FindFirstValue(nameof(CustomerUserData.UserId)) ?? "",
                    UserName = principal.FindFirstValue(nameof(CustomerUserData.UserName)) ?? "",
                    DisplayName = principal.FindFirstValue(nameof(CustomerUserData.DisplayName)) ?? "",
                    Email = principal.FindFirstValue(nameof(CustomerUserData.Email)) ?? "",
                    Photo = principal.FindFirstValue(nameof(CustomerUserData.Photo)) ?? "",
                };
            }
            catch { return null; }
        }
    }
}
