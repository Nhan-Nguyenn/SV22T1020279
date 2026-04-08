namespace SV22T1020279.Admin
{
    /// <summary>
    /// Lớp đại diện cho kết quả trả về khi gọi API nội bộ
    /// </summary>
    public class ApiResult
    {
        /// <summary>
        /// Khởi tạo đối tượng ApiResult với mã kết quả và thông báo
        /// </summary>
        /// <param name="code">Mã kết quả (1: thành công, 0: không thành công)</param>
        /// <param name="message">Thông báo lỗi hoặc chuỗi rỗng nếu thành công</param>
        public ApiResult(int code, string message) {
            Code = code;
            Message = message;
        }
        /// <summary>
        /// Mã kết quả trả về (quy ước: 1 là thành công, 0 là không thành công)
        /// </summary>
        public int Code { get; set; }
        /// <summary>
        /// Thông báo lỗi nếu có, ngược lại để rỗng
        /// </summary>
        public string Message { get; set; } = "";
    }
}
