using Microsoft.AspNetCore.Mvc.Rendering;
using SV22T1020279.BusinessLayers;
using SV22T1020279.Models.Common;
using SV22T1020279.Models.Sales;

namespace SV22T1020279.Shop
{
    /// <summary>
    /// Lớp tĩnh cung cấp các phương thức tiện ích tạo danh sách lựa chọn
    /// (<see cref="SelectListItem"/>) dùng cho các DropDownList trong giao diện.
    /// </summary>
    public static class SelectListHelper
    {
        /// <summary>
        /// Lấy danh sách khách hàng dưới dạng SelectList để hiển thị trong DropDownList.
        /// Phần tử đầu tiên là tùy chọn mặc định "-- Chọn khách hàng --".
        /// </summary>
        /// <returns>Danh sách <see cref="SelectListItem"/> chứa tất cả khách hàng.</returns>
        public static async Task<List<SelectListItem>> Customers()
        {
            var list = new List<SelectListItem>() { new SelectListItem() { Value = "0", Text = "-- Chọn khách hàng --" } };
            var input = new PaginationSearchInput() { Page = 1, PageSize = 9999, SearchValue = "" };
            var result = await PartnerDataService.ListCustomersAsync(input);
            foreach (var item in result.DataItems)
            {
                list.Add(new SelectListItem() { Value = item.CustomerID.ToString(), Text = item.CustomerName });
            }
            return list;
        }

        /// <summary>
        /// Lấy danh sách tỉnh/thành phố dưới dạng SelectList để hiển thị trong DropDownList.
        /// Phần tử đầu tiên là tùy chọn mặc định "-- Tỉnh/Thành phố --".
        /// </summary>
        /// <returns>Danh sách <see cref="SelectListItem"/> chứa tất cả tỉnh/thành phố.</returns>
        public static async Task<List<SelectListItem>> Provinces()
        {
            var list = new List<SelectListItem>()
            {
                new SelectListItem() { Value = "", Text = "-- Tỉnh/Thành phố --"}
            };
            var result = await DictionaryDataService.ListProvincesAsync();
            foreach (var item in result)
            {
                list.Add(new SelectListItem()
                {
                    Value = item.ProvinceName,
                    Text = item.ProvinceName
                });
            }
            return list;
        }

        /// <summary>
        /// Lấy danh sách loại hàng (danh mục sản phẩm) dưới dạng SelectList.
        /// Phần tử đầu tiên là tùy chọn mặc định "-- Loại hàng --".
        /// </summary>
        /// <returns>Danh sách <see cref="SelectListItem"/> chứa tất cả loại hàng.</returns>
        public static async Task<List<SelectListItem>> Categories()
        {
            var list = new List<SelectListItem>()
            {
                new SelectListItem() { Value = "0", Text = "-- Loại hàng --"}
            };
            var input = new PaginationSearchInput() { Page = 1, PageSize = int.MaxValue, SearchValue = "" };
            var result = await CatalogDataService.ListCategoriesAsync(input);
            foreach (var item in result.DataItems)
            {
                list.Add(new SelectListItem()
                {
                    Value = item.CategoryID.ToString(),
                    Text = item.CategoryName
                });
            }
            return list;
        }

        /// <summary>
        /// Lấy danh sách nhà cung cấp dưới dạng SelectList để hiển thị trong DropDownList.
        /// Phần tử đầu tiên là tùy chọn mặc định "-- Nhà cung cấp --".
        /// </summary>
        /// <returns>Danh sách <see cref="SelectListItem"/> chứa tất cả nhà cung cấp.</returns>
        public static async Task<List<SelectListItem>> Suppliers()
        {
            var list = new List<SelectListItem>()
            {
                new SelectListItem() { Value = "0", Text = "-- Nhà cung cấp --"}
            };
            var input = new PaginationSearchInput() { Page = 1, PageSize = int.MaxValue, SearchValue = "" };
            var result = await PartnerDataService.ListSuppliersAsync(input);
            foreach (var item in result.DataItems)
            {
                list.Add(new SelectListItem()
                {
                    Value = item.SupplierID.ToString(),
                    Text = item.SupplierName
                });
            }
            return list;
        }

        /// <summary>
        /// Trả về danh sách các trạng thái đơn hàng dưới dạng SelectList.
        /// Phần tử đầu tiên là tùy chọn mặc định "-- Trạng thái ---".
        /// </summary>
        /// <returns>Danh sách <see cref="SelectListItem"/> chứa tất cả trạng thái đơn hàng.</returns>
        public static List<SelectListItem> OrderStatus()
        {
            return new List<SelectListItem>
            {
                new SelectListItem() { Value = "", Text = "-- Trạng thái ---" },
                new SelectListItem() { Value = OrderStatusEnum.New.ToString(), Text = OrderStatusEnum.New.GetDescription() },
                new SelectListItem() { Value = OrderStatusEnum.Accepted.ToString(), Text = OrderStatusEnum.Accepted.GetDescription() },
                new SelectListItem() { Value = OrderStatusEnum.Shipping.ToString(), Text = OrderStatusEnum.Shipping.GetDescription() },
                new SelectListItem() { Value = OrderStatusEnum.Completed.ToString(), Text = OrderStatusEnum.Completed.GetDescription() },
                new SelectListItem() { Value = OrderStatusEnum.Rejected.ToString(), Text = OrderStatusEnum.Rejected.GetDescription() },
                new SelectListItem() { Value = OrderStatusEnum.Cancelled.ToString(), Text = OrderStatusEnum.Cancelled.GetDescription() },
            };
        }

        /// <summary>
        /// Lấy danh sách người giao hàng (Shipper) dưới dạng SelectList.
        /// Phần tử đầu tiên là tùy chọn mặc định "-- Chọn người giao hàng ---".
        /// </summary>
        /// <returns>Danh sách <see cref="SelectListItem"/> chứa tất cả người giao hàng.</returns>
        public static async Task<List<SelectListItem>> Shippers()
        {
            var list = new List<SelectListItem>()
            {
                new SelectListItem() { Value = "0", Text = "-- Chọn người giao hàng ---" }
            };

            var input = new PaginationSearchInput() { Page = 1, PageSize = int.MaxValue, SearchValue = "" };
            var result = await PartnerDataService.ListShippersAsync(input);

            foreach (var item in result.DataItems)
            {
                list.Add(new SelectListItem()
                {
                    Value = item.ShipperID.ToString(),
                    Text = item.ShipperName
                });
            }
            return list;
        }
    }
}
