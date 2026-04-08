using SV22T1020279.Models.Partner;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SV22T1020279.DataLayers.Interfaces
{
    /// <summary>
    /// Định nghĩa các phép xử lý dữ liệu liên quan đến nhà cung cấp,
    /// kế thừa các thao tác CRUD cơ bản từ IGenericRepository
    /// </summary>
    public interface ISupplierRepository : IGenericRepository<Supplier>
    {
        /// <summary>
        /// Kiểm tra xem địa chỉ email của nhà cung cấp có hợp lệ (không bị trùng) hay không
        /// </summary>
        /// <param name="email">Địa chỉ email cần kiểm tra</param>
        /// <param name="supplierID">
        /// Nếu supplierID = 0: kiểm tra email cho nhà cung cấp mới.
        /// Nếu supplierID khác 0: kiểm tra email cho nhà cung cấp có mã tương ứng (bỏ qua chính bản ghi đó)
        /// </param>
        /// <returns>True nếu email hợp lệ (không trùng), ngược lại False</returns>
        Task<bool> ValidateEmailAsync(string email, int supplierID = 0);
    }
}
