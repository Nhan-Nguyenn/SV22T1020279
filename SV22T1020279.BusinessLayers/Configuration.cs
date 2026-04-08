namespace SV22T1020279.BusinessLayers
{
    /// <summary>
    /// Lớp cấu hình cho tầng nghiệp vụ (Business Layer).
    /// Lưu trữ các thông tin cấu hình dùng chung như chuỗi kết nối cơ sở dữ liệu.
    /// </summary>
    public static class Configuration
    {
        private static string _connectionString = string.Empty;

        /// <summary>
        /// Khởi tạo cấu hình cho Business Layer.
        /// Phương thức này phải được gọi trước khi ứng dụng bắt đầu chạy.
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối đến cơ sở dữ liệu.</param>
        public static void Initialize(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Chuỗi kết nối đến cơ sở dữ liệu đã được khởi tạo.
        /// </summary>
        public static string ConnectionString => _connectionString;
    }
}
