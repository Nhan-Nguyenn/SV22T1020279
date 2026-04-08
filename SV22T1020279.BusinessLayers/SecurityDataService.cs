using SV22T1020279.DataLayers.Interfaces;
using SV22T1020279.DataLayers.SQLServer;
using SV22T1020279.Models.Security;

namespace SV22T1020279.BusinessLayers
{
    /// <summary>
    /// Xử lý nghiệp vụ liên quan đến bảo mật (đăng nhập, đổi mật khẩu)
    /// </summary>
    public static class SecurityDataService
    {
        private static readonly IUserAccountRepository customerAccountDB;
        private static readonly IUserAccountRepository employeeAccountDB;

        static SecurityDataService()
        {
            customerAccountDB = new CustomerAccountRepository(Configuration.ConnectionString);
            employeeAccountDB = new EmployeeAccountRepository(Configuration.ConnectionString);
        }

        /// <summary>
        /// Xác thực đăng nhập (password phải được hash MD5 trước khi truyền vào)
        /// </summary>
        public static async Task<UserAccount?> AuthorizeAsync(string userName, string password)
        {
            // 1. Check nhân viên trước (admin)
            var user = await employeeAccountDB.Authorize(userName, password);
            if (user != null)
                return user;

            // 2. Nếu không phải nhân viên → check customer
            user = await customerAccountDB.Authorize(userName, password);
            return user;
        }

        /// <summary>
        /// Đổi mật khẩu (password phải được hash MD5 trước khi truyền vào)
        /// </summary>
        public static async Task<bool> ChangePasswordAsync(string userName, string newPassword)
        {
            // thử đổi bên employee trước
            if (await employeeAccountDB.ChangePasswordAsync(userName, newPassword))
                return true;

            // nếu không có thì đổi bên customer
            return await customerAccountDB.ChangePasswordAsync(userName, newPassword);
        }

        /// <summary>
        /// Kiểm tra mật khẩu đúng không (password phải được hash MD5 trước khi truyền vào)
        /// </summary>
        public static async Task<bool> VerifyPasswordAsync(string userName, string password)
        {
            var user = await AuthorizeAsync(userName, password);
            return user != null;
        }
    }
}