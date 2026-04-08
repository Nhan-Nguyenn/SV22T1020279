using Newtonsoft.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace SV22T1020279.Shop
{
    /// <summary>
    /// Lớp tĩnh cung cấp các tiện ích truy cập ngữ cảnh ứng dụng web,
    /// bao gồm HTTP context, cấu hình, biến môi trường và session.
    /// </summary>
    public static class ApplicationContext
    {
        private static IHttpContextAccessor? _httpContextAccessor;
        private static IWebHostEnvironment? _webHostEnvironment;
        private static IConfiguration? _configuration;

        /// <summary>
        /// Khởi tạo và cấu hình các dependency cần thiết cho lớp ApplicationContext.
        /// Phương thức này phải được gọi một lần trong quá trình khởi động ứng dụng.
        /// </summary>
        /// <param name="httpContextAccessor">Đối tượng truy cập HTTP context hiện tại.</param>
        /// <param name="webHostEnvironment">Đối tượng cung cấp thông tin môi trường web host.</param>
        /// <param name="configuration">Đối tượng cấu hình ứng dụng.</param>
        public static void Configure(IHttpContextAccessor httpContextAccessor, IWebHostEnvironment webHostEnvironment, IConfiguration configuration)
        {
            _httpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
            _webHostEnvironment = webHostEnvironment ?? throw new ArgumentNullException(nameof(webHostEnvironment));
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        }

        /// <summary>
        /// Trả về HTTP context của yêu cầu hiện tại.
        /// </summary>
        public static HttpContext? HttpContext => _httpContextAccessor?.HttpContext;

        /// <summary>
        /// Trả về thông tin môi trường web host (tên môi trường, đường dẫn gốc, v.v.).
        /// </summary>
        public static IWebHostEnvironment? WebHostEnvironment => _webHostEnvironment;

        /// <summary>
        /// Trả về đối tượng cấu hình ứng dụng (appsettings.json, biến môi trường, v.v.).
        /// </summary>
        public static IConfiguration? Configuration => _configuration;

        /// <summary>
        /// Trả về URL gốc của ứng dụng (scheme + host), ví dụ: https://localhost:5001/.
        /// </summary>
        public static string BaseURL => $"{HttpContext?.Request.Scheme}://{HttpContext?.Request.Host}/";

        /// <summary>
        /// Trả về đường dẫn tuyệt đối đến thư mục wwwroot của ứng dụng.
        /// </summary>
        public static string WWWRootPath => _webHostEnvironment?.WebRootPath ?? string.Empty;

        /// <summary>
        /// Trả về đường dẫn tuyệt đối đến thư mục gốc của ứng dụng (content root).
        /// </summary>
        public static string ApplicationRootPath => _webHostEnvironment?.ContentRootPath ?? string.Empty;

        /// <summary>
        /// Lưu một đối tượng vào session theo khóa chỉ định.
        /// Đối tượng sẽ được tuần tự hóa sang JSON trước khi lưu.
        /// </summary>
        /// <param name="key">Khóa định danh dữ liệu trong session.</param>
        /// <param name="value">Đối tượng cần lưu vào session.</param>
        public static void SetSessionData(string key, object value)
        {
            try
            {
                string sValue = JsonConvert.SerializeObject(value);
                if (!string.IsNullOrEmpty(sValue))
                {
                    _httpContextAccessor?.HttpContext?.Session.SetString(key, sValue);
                }
            }
            catch { }
        }

        /// <summary>
        /// Đọc và giải tuần tự hóa dữ liệu từ session theo khóa chỉ định.
        /// </summary>
        /// <typeparam name="T">Kiểu dữ liệu cần đọc từ session.</typeparam>
        /// <param name="key">Khóa định danh dữ liệu trong session.</param>
        /// <returns>Đối tượng kiểu <typeparamref name="T"/> nếu tìm thấy; ngược lại trả về <c>null</c>.</returns>
        public static T? GetSessionData<T>(string key) where T : class
        {
            try
            {
                string sValue = _httpContextAccessor?.HttpContext?.Session.GetString(key) ?? "";
                if (!string.IsNullOrEmpty(sValue))
                {
                    return JsonConvert.DeserializeObject<T>(sValue);
                }
            }
            catch { }
            return null;
        }

        /// <summary>
        /// Lấy giá trị cấu hình theo tên khóa từ appsettings.json hoặc các nguồn cấu hình khác.
        /// </summary>
        /// <param name="name">Tên khóa cấu hình cần lấy.</param>
        /// <returns>Giá trị chuỗi tương ứng, hoặc chuỗi rỗng nếu không tìm thấy.</returns>
        public static string GetConfigValue(string name)
        {
            return _configuration?[name] ?? string.Empty;
        }

        /// <summary>
        /// Đọc và ánh xạ một section cấu hình sang đối tượng kiểu <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">Kiểu đối tượng cần ánh xạ từ section cấu hình.</typeparam>
        /// <param name="name">Tên section trong file cấu hình.</param>
        /// <returns>Đối tượng kiểu <typeparamref name="T"/> đã được điền dữ liệu từ cấu hình.</returns>
        public static T GetConfigSection<T>(string name) where T : new()
        {
            var value = new T();
            _configuration?.GetSection(name).Bind(value);
            return value;
        }

        /// <summary>
        /// Trả về số lượng bản ghi trên mỗi trang, đọc từ cấu hình "PageSize".
        /// Mặc định là 12 nếu không tìm thấy hoặc không hợp lệ.
        /// </summary>
        public static int PageSize
        {
            get
            {
                var val = GetConfigValue("PageSize");
                return int.TryParse(val, out int result) ? result : 15;
            }
        }
    }
}
