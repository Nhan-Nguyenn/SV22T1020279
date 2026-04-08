namespace SV22T1020279.DataLayers.Interfaces
{
    /// <summary>
    /// Định nghĩa các phép xử lý dữ liệu dùng cho từ điển dữ liệu (data dictionary),
    /// thường áp dụng cho các danh mục tham chiếu như tỉnh thành, loại hàng, v.v.
    /// </summary>
    /// <typeparam name="T">Kiểu dữ liệu của entity từ điển</typeparam>
    public interface IDataDictionaryRepository<T> where T : class
    {
        /// <summary>
        /// Lấy toàn bộ danh sách dữ liệu từ điển (không phân trang)
        /// </summary>
        /// <returns>Danh sách tất cả bản ghi kiểu T</returns>
        Task<List<T>> ListAsync();
    }
}
