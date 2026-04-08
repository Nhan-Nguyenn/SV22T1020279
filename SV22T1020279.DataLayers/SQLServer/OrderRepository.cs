using Dapper;
using SV22T1020279.DataLayers.Interfaces;
using SV22T1020279.Models.Common;
using SV22T1020279.Models.Sales;
using Microsoft.Data.SqlClient;

namespace SV22T1020279.DataLayers.SQLServer
{
    /// <summary>
    /// Lớp thực hiện các thao tác truy xuất dữ liệu liên quan đến đơn hàng trong SQL Server
    /// thông qua thư viện Dapper, cài đặt interface IOrderRepository
    /// </summary>
    public class OrderRepository : IOrderRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Khởi tạo repository với chuỗi kết nối đến SQL Server
        /// </summary>
        public OrderRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        private SqlConnection GetConnection() => new SqlConnection(_connectionString);

        /// <summary>
        /// Lập đơn hàng mới bao gồm thông tin đơn và danh sách chi tiết mặt hàng.
        /// Toàn bộ thao tác được thực hiện trong một transaction.
        /// </summary>
        public async Task<int> AddOrderAsync(Order data, IEnumerable<OrderDetailViewInfo> details)
        {
            using var connection = GetConnection();
            connection.Open();

            using var transaction = connection.BeginTransaction();

            try
            {
                string sqlOrder = @"INSERT INTO Orders(CustomerID, EmployeeID, OrderTime, Status, DeliveryProvince, DeliveryAddress)
                            VALUES(@CustomerID, @EmployeeID, @OrderTime, @Status, @DeliveryProvince, @DeliveryAddress);
                            SELECT CAST(SCOPE_IDENTITY() AS INT);";

                int orderID = await connection.ExecuteScalarAsync<int>(sqlOrder, data, transaction: transaction);

                string sqlDetail = @"INSERT INTO OrderDetails(OrderID, ProductID, Quantity, SalePrice)
                             VALUES(@OrderID, @ProductID, @Quantity, @SalePrice)";

                foreach (var item in details)
                {
                    await connection.ExecuteAsync(sqlDetail, new
                    {
                        OrderID = orderID,
                        ProductID = item.ProductID,
                        Quantity = item.Quantity,
                        SalePrice = item.SalePrice
                    }, transaction: transaction);
                }

                transaction.Commit();
                return orderID;
            }
            catch (Exception)
            {
                transaction.Rollback();
                return 0;
            }
        }

        /// <summary>
        /// Xóa đơn hàng và toàn bộ chi tiết liên quan theo mã đơn hàng
        /// </summary>
        public async Task<bool> DeleteAsync(int orderID)
        {
            using var connection = GetConnection();

            await connection.ExecuteAsync("DELETE FROM OrderDetails WHERE OrderID=@orderID", new { orderID });
            return await connection.ExecuteAsync("DELETE FROM Orders WHERE OrderID=@orderID", new { orderID }) > 0;
        }

        /// <summary>
        /// Lấy thông tin chi tiết của một đơn hàng, bao gồm thông tin khách hàng,
        /// nhân viên xử lý và người giao hàng thông qua JOIN
        /// </summary>
        public async Task<OrderViewInfo?> GetAsync(int orderID)
        {
            using var connection = GetConnection();

            string sql = @"
                SELECT O.*,
                    C.CustomerName,
                    C.ContactName AS CustomerContactName,
                    C.Email AS CustomerEmail,
                    C.Phone AS CustomerPhone,
                    C.Address AS CustomerAddress,
                    E.FullName AS EmployeeName,
                    S.ShipperName,
                    S.Phone AS ShipperPhone
                FROM Orders O
                LEFT JOIN Customers C ON O.CustomerID = C.CustomerID
                LEFT JOIN Employees E ON O.EmployeeID = E.EmployeeID
                LEFT JOIN Shippers S ON O.ShipperID = S.ShipperID
                WHERE O.OrderID = @orderID";

            return await connection.QueryFirstOrDefaultAsync<OrderViewInfo>(sql, new { orderID });
        }

        /// <summary>
        /// Cập nhật toàn bộ thông tin của đơn hàng trong cơ sở dữ liệu
        /// </summary>
        public async Task<bool> UpdateAsync(Order data)
        {
            using var connection = GetConnection();

            string sql = @"UPDATE Orders
                   SET CustomerID = @CustomerID,
                       EmployeeID = @EmployeeID,
                       AcceptTime = @AcceptTime,
                       ShipperID = @ShipperID,
                       ShippedTime = @ShippedTime,
                       FinishedTime = @FinishedTime,
                       Status = @Status,
                       DeliveryProvince = @DeliveryProvince,
                       DeliveryAddress = @DeliveryAddress
                   WHERE OrderID = @OrderID";

            return await connection.ExecuteAsync(sql, data) > 0;
        }

        /// <summary>
        /// Tìm kiếm và lấy danh sách đơn hàng dưới dạng phân trang.
        /// Hỗ trợ lọc theo tên khách hàng, trạng thái và khoảng thời gian đặt hàng.
        /// </summary>
        public async Task<PagedResult<OrderViewInfo>> ListAsync(OrderSearchInput input)
        {
            using var connection = GetConnection();

            var condition = "";
            var parameters = new DynamicParameters();

            if (!string.IsNullOrWhiteSpace(input.SearchValue))
            {
                condition += " AND C.CustomerName LIKE @SearchValue";
                parameters.Add("SearchValue", $"%{input.SearchValue}%");
            }

            if (input.Status.HasValue)
            {
                condition += " AND O.Status = @Status";
                parameters.Add("Status", input.Status.Value);
            }

            if (input.DateFrom.HasValue)
            {
                condition += " AND O.OrderTime >= @FromTime";
                parameters.Add("FromTime", input.DateFrom.Value);
            }

            if (input.DateTo.HasValue)
            {
                condition += " AND O.OrderTime <= @ToTime";
                parameters.Add("ToTime", input.DateTo.Value);
            }

            string sqlCount;
            if (!string.IsNullOrWhiteSpace(input.SearchValue))
            {
                sqlCount = $@"SELECT COUNT(*) FROM Orders O
                              LEFT JOIN Customers C ON O.CustomerID = C.CustomerID
                              WHERE 1=1 {condition}";
            }
            else
            {
                sqlCount = $@"SELECT COUNT(*) FROM Orders O WHERE 1=1 {condition}";
            }

            int count = await connection.ExecuteScalarAsync<int>(sqlCount, parameters);

            string sqlData = $@"
                SELECT O.OrderID, O.CustomerID, O.EmployeeID, O.OrderTime, O.AcceptTime, O.Status,
                       C.CustomerName, C.Phone AS CustomerPhone,
                       E.FullName AS EmployeeName,
                       ISNULL(T.TotalPrice, 0) AS TotalPrice
                FROM Orders O
                LEFT JOIN Customers C ON O.CustomerID = C.CustomerID
                LEFT JOIN Employees E ON O.EmployeeID = E.EmployeeID
                OUTER APPLY (
                    SELECT SUM(Quantity * SalePrice) AS TotalPrice
                    FROM OrderDetails WHERE OrderID = O.OrderID
                ) T
                WHERE 1=1 {condition}
                ORDER BY O.OrderTime DESC
                OFFSET @offset ROWS FETCH NEXT @pagesize ROWS ONLY";

            parameters.Add("offset", (input.Page - 1) * input.PageSize);
            parameters.Add("pagesize", input.PageSize);

            var data = await connection.QueryAsync<OrderViewInfo>(sqlData, parameters);

            return new PagedResult<OrderViewInfo>()
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = count,
                DataItems = data.ToList()
            };
        }

        // ORDER DETAIL

        /// <summary>
        /// Lấy danh sách tất cả mặt hàng trong một đơn hàng
        /// </summary>
        public async Task<List<OrderDetailViewInfo>> ListDetailsAsync(int orderID)
        {
            using var connection = GetConnection();

            string sql = @"
                SELECT OD.OrderID, OD.ProductID, OD.Quantity, OD.SalePrice,
                       P.ProductName, P.Unit, P.Photo
                FROM OrderDetails OD
                JOIN Products P ON OD.ProductID = P.ProductID
                WHERE OD.OrderID = @orderID";

            var data = await connection.QueryAsync<OrderDetailViewInfo>(sql, new { orderID });
            return data.ToList();
        }

        /// <summary>
        /// Lấy thông tin chi tiết của một mặt hàng cụ thể trong đơn hàng
        /// </summary>
        public async Task<OrderDetailViewInfo?> GetDetailAsync(int orderID, int productID)
        {
            using var connection = GetConnection();

            string sql = @"
                SELECT OD.OrderID, OD.ProductID, OD.Quantity, OD.SalePrice,
                       P.ProductName, P.Unit, P.Photo
                FROM OrderDetails OD
                JOIN Products P ON OD.ProductID = P.ProductID
                WHERE OD.OrderID = @orderID AND OD.ProductID = @productID";

            return await connection.QueryFirstOrDefaultAsync<OrderDetailViewInfo>(sql, new { orderID, productID });
        }

        /// <summary>
        /// Bổ sung một mặt hàng vào đơn hàng
        /// </summary>
        public async Task<bool> AddDetailAsync(OrderDetail data)
        {
            using var connection = GetConnection();

            string sql = @"INSERT INTO OrderDetails(OrderID,ProductID,Quantity,SalePrice)
                           VALUES(@OrderID,@ProductID,@Quantity,@SalePrice)";

            return await connection.ExecuteAsync(sql, data) > 0;
        }

        /// <summary>
        /// Cập nhật số lượng và giá bán của một mặt hàng trong đơn hàng
        /// </summary>
        public async Task<bool> UpdateDetailAsync(OrderDetail data)
        {
            using var connection = GetConnection();

            string sql = @"UPDATE OrderDetails
                           SET Quantity=@Quantity, SalePrice=@SalePrice
                           WHERE OrderID=@OrderID AND ProductID=@ProductID";

            return await connection.ExecuteAsync(sql, data) > 0;
        }

        /// <summary>
        /// Xóa một mặt hàng khỏi đơn hàng
        /// </summary>
        public async Task<bool> DeleteDetailAsync(int orderID, int productID)
        {
            using var connection = GetConnection();

            string sql = @"DELETE FROM OrderDetails WHERE OrderID=@orderID AND ProductID=@productID";

            return await connection.ExecuteAsync(sql, new { orderID, productID }) > 0;
        }

        /// <summary>
        /// Lấy danh sách đơn hàng của một khách hàng cụ thể với hỗ trợ phân trang và lọc theo trạng thái
        /// </summary>
        public async Task<PagedResult<OrderViewInfo>> ListByCustomerAsync(int customerID, OrderSearchInput input)
        {
            using var connection = GetConnection();

            var parameters = new DynamicParameters();
            parameters.Add("customerID", customerID);

            string condition = " AND O.CustomerID = @customerID";

            if (input.Status.HasValue)
            {
                condition += " AND O.Status = @Status";
                parameters.Add("Status", input.Status.Value);
            }

            string sqlCount = $"SELECT COUNT(*) FROM Orders O WHERE 1=1 {condition}";
            int count = await connection.ExecuteScalarAsync<int>(sqlCount, parameters);

            string sqlData = $@"
                SELECT O.OrderID, O.CustomerID, O.EmployeeID, O.OrderTime, O.AcceptTime,
                       O.ShippedTime, O.FinishedTime, O.Status,
                       O.DeliveryProvince, O.DeliveryAddress,
                       E.FullName AS EmployeeName,
                       S.ShipperName, S.Phone AS ShipperPhone,
                       ISNULL(T.TotalPrice, 0) AS TotalPrice
                FROM Orders O
                LEFT JOIN Employees E ON O.EmployeeID = E.EmployeeID
                LEFT JOIN Shippers S ON O.ShipperID = S.ShipperID
                OUTER APPLY (
                    SELECT SUM(Quantity * SalePrice) AS TotalPrice
                    FROM OrderDetails WHERE OrderID = O.OrderID
                ) T
                WHERE 1=1 {condition}
                ORDER BY O.OrderTime DESC
                OFFSET @offset ROWS FETCH NEXT @pagesize ROWS ONLY";

            parameters.Add("offset", (input.Page - 1) * input.PageSize);
            parameters.Add("pagesize", input.PageSize);

            var data = await connection.QueryAsync<OrderViewInfo>(sqlData, parameters);

            return new PagedResult<OrderViewInfo>
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = count,
                DataItems = data.ToList()
            };
        }

        /// <summary>
        /// Lấy thông tin đơn hàng theo mã khách hàng và mã đơn hàng để kiểm tra quyền sở hữu
        /// </summary>
        public async Task<OrderViewInfo?> GetByCustomerAsync(int customerID, int orderID)
        {
            using var connection = GetConnection();

            string sql = @"
                SELECT O.*, E.FullName AS EmployeeName,
                       S.ShipperName, S.Phone AS ShipperPhone,
                       ISNULL(T.TotalPrice, 0) AS TotalPrice
                FROM Orders O
                LEFT JOIN Employees E ON O.EmployeeID = E.EmployeeID
                LEFT JOIN Shippers S ON O.ShipperID = S.ShipperID
                OUTER APPLY (
                    SELECT SUM(Quantity * SalePrice) AS TotalPrice
                    FROM OrderDetails WHERE OrderID = O.OrderID
                ) T
                WHERE O.OrderID = @orderID AND O.CustomerID = @customerID";

            return await connection.QueryFirstOrDefaultAsync<OrderViewInfo>(sql, new { orderID, customerID });
        }
    }
}
