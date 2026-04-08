using System.Security.Cryptography;
using System.Text;

namespace SV22T1020279.Shop
{
    /// <summary>
    /// Lớp tĩnh cung cấp các hàm tiện ích mã hóa và băm dữ liệu,
    /// dùng để bảo vệ thông tin nhạy cảm như mật khẩu người dùng.
    /// </summary>
    public static class CryptHelper
    {
        /// <summary>
        /// Băm một chuỗi văn bản bằng thuật toán MD5 và trả về chuỗi hex 32 ký tự.
        /// Thường dùng để băm mật khẩu trước khi lưu vào cơ sở dữ liệu.
        /// </summary>
        /// <param name="input">Chuỗi văn bản cần băm (ví dụ: mật khẩu người dùng).</param>
        /// <returns>
        /// Chuỗi hex 32 ký tự thường (lowercase) đại diện cho giá trị băm MD5.
        /// Trả về chuỗi rỗng nếu <paramref name="input"/> là null hoặc rỗng.
        /// </returns>
        public static string HashMD5(string input)
        {
            if (string.IsNullOrEmpty(input))
                return string.Empty;

            using (MD5 md5 = MD5.Create())
            {
                byte[] inputBytes = Encoding.UTF8.GetBytes(input);
                byte[] hashBytes = md5.ComputeHash(inputBytes);

                StringBuilder sb = new StringBuilder();
                foreach (byte b in hashBytes)
                {
                    sb.Append(b.ToString("x2"));
                }
                return sb.ToString();
            }
        }
    }
}
