using Dapper;
using Microsoft.Data.SqlClient;
using System.Data;
using ShopMall.Models;
using ShopMall.Interfaces;

namespace ShopMall.Services
{
    public class OrderService : IOrderService
    {
        private readonly string _dbKey;

        public OrderService(IConfiguration configuration)
        {
            _dbKey = configuration.GetConnectionString("DefaultConnection");
        }

        public async Task<IEnumerable<Order>> GetAllOrders()
        {
            using var db = new SqlConnection(_dbKey);
            var query = "SELECT * FROM Orders";
            return await db.QueryAsync<Order>(query);
        }

        public async Task<Order?> GetOrderById(int orderId)
        {
            using var db = new SqlConnection(_dbKey);

            // ดึงข้อมูลคำสั่งซื้อ
            var orderQuery = "SELECT * FROM Orders WHERE OrderId = @OrderId";
            var order = await db.QueryFirstOrDefaultAsync<Order>(orderQuery, new { OrderId = orderId });

            if (order != null)
            {
                // ดึงข้อมูลรายการสินค้าและข้อมูล ProductImages โดยไม่ต้องใช้ splitOn
                var itemsQuery = @"
            SELECT oi.OrderId, oi.ProductId, oi.Quantity, oi.FlashSaleId, oi.UnitPrice, oi.SubtotalAmount,
                   p.ProductName, p.Price,
                   pi.Id, pi.ProductId, pi.ImageName, pi.ImageType, pi.OrderImage
            FROM OrderItems oi
            JOIN Products p ON p.ProductId = oi.ProductId
            LEFT JOIN ProductImages pi ON pi.ProductId = p.ProductId AND pi.ImageType = 'Main'
            WHERE oi.OrderId = @OrderId";

                // ดึงข้อมูล OrderItems
                var items = await db.QueryAsync<OrderItem, ProductImage, OrderItem>(
                    itemsQuery,
                    (orderItem, productImage) =>
                    {
                        // เชื่อมข้อมูล ProductImage กับ OrderItem
                        orderItem.ProductImage = productImage;
                        return orderItem;
                    },
                    new { OrderId = orderId },
                    splitOn: "Id" 
                );

                order.Items = items.ToList();
            }

            return order;
        }

        public async Task<IEnumerable<Order>> GetOrdersByUserId(Guid userId)
        {
            using var db = new SqlConnection(_dbKey);

            // ดึงข้อมูล Orders ตาม UserId
            var orders = (await db.QueryAsync<Order>(
                "SELECT * FROM Orders WHERE UserId = @UserId",
                new { UserId = userId }
            )).ToList();

            if (orders.Count == 0)
                return orders;

            var orderIds = orders.Select(o => o.OrderId).ToList();

            // คำสั่ง SQL สำหรับดึงข้อมูล OrderItems พร้อมข้อมูล Product, FlashSales และ ProductImages
            var query = @"
            SELECT oi.OrderId, oi.ProductId, oi.Quantity, oi.SubtotalAmount, oi.UnitPrice,
                   p.ProductName, p.Price,
                   fs.FS_Price, fs.StartTime, fs.EndTime,
                   pi.Id, pi.ProductId, pi.ImageName, pi.ImageType, pi.OrderImage
            FROM OrderItems oi
            JOIN Products p ON oi.ProductId = p.ProductId
            LEFT JOIN FlashSales fs ON fs.FlashSaleId = oi.FlashSaleId
            LEFT JOIN ProductImages pi ON pi.ProductId = p.ProductId AND pi.ImageType = 'Main'
            WHERE oi.OrderId IN @OrderIds";

            // ดึงข้อมูล OrderItems และ ProductImage
            var items = await db.QueryAsync<OrderItem, ProductImage, OrderItem>(query,
                (orderItem, image) =>
                {
                    orderItem.ProductImage = image;
                    return orderItem;
                },
                new { OrderIds = orderIds },
                splitOn: "Id"
            );

            // Group OrderItems ตาม OrderId เพื่อเพิ่มประสิทธิภาพ
            var groupedItems = items.ToLookup(i => i.OrderId);

            // กำหนด Items ในแต่ละ Order
            foreach (var order in orders)
            {
                order.Items = groupedItems[order.OrderId].ToList();
            }

            return orders;
        }

        public async Task<int> CreateOrderAsync(Order order)
        {
            using var db = new SqlConnection(_dbKey);
            await db.OpenAsync();
            using var transaction = db.BeginTransaction();

            try
            {
                // Insert Order
                var orderQuery = @"
        INSERT INTO Orders (UserId, Datetime, TotalAmount, SubtotalAmount, DiscountAmount, ShippingFee, RecipientName, ShippingAddress, PostalCode, PhoneNumber)
        VALUES (@UserId, GETDATE(), @TotalAmount, @SubtotalAmount, @DiscountAmount, @ShippingFee, @RecipientName, @ShippingAddress, @PostalCode, @PhoneNumber);
        SELECT CAST(SCOPE_IDENTITY() as int);";

                var orderId = await db.QuerySingleAsync<int>(
                    orderQuery,
                    new
                    {
                        order.UserId,
                        order.TotalAmount,
                        order.SubtotalAmount,
                        order.DiscountAmount,
                        order.ShippingFee,
                        order.RecipientName,
                        order.ShippingAddress,
                        order.PostalCode,
                        order.PhoneNumber
                    },
                    transaction
                );

                foreach (var item in order.Items)
                {

                    var affected = await db.ExecuteAsync(
                        @"UPDATE Products 
                  SET Quantity = Quantity - @Quantity
                  WHERE ProductId = @ProductId AND Quantity >= @Quantity",
                        new { item.ProductId, item.Quantity },
                        transaction
                    );

                    if (affected == 0)
                        throw new Exception("Not enough stock available.");

                    await db.ExecuteAsync(
                        @"INSERT INTO OrderItems 
                  (OrderId, ProductId, Quantity, FlashSaleId, UnitPrice, SubtotalAmount)
                  VALUES (@OrderId, @ProductId, @Quantity, @FlashSaleId, @UnitPrice, @SubtotalAmount)",
                        new
                        {
                            OrderId = orderId,
                            item.ProductId,
                            item.Quantity,
                            item.FlashSaleId,
                            item.UnitPrice,
                            item.SubtotalAmount
                        },
                        transaction
                    );
                }

                await transaction.CommitAsync();
                return orderId;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                throw new Exception("An error occurred while creating the order.", ex);
            }
        }

        public async Task<bool> PurchaseFromFlashSaleAsync(int productId, int quantity)
        {
            bool isFlashSaleAvailable = await IsFlashSaleAvailableAsync(productId);
            if (!isFlashSaleAvailable)
            {
                await StopFlashSaleIfNeededAsync(productId);
                throw new Exception("สินค้าหมดแล้วในช่วง Flash Sale นี้");
            }

            bool isStockReduced = await ReduceProductStockAsync(productId, quantity);
            if (!isStockReduced)
            {
                await StopFlashSaleIfNeededAsync(productId);
                throw new Exception("ไม่สามารถลดสต็อกสินค้าได้เนื่องจากไม่มีสินค้าพอ");
            }

            return true;
        }


        public async Task<bool> IsFlashSaleAvailableAsync(int productId)
        {
            var query = @"
            SELECT COUNT(1)
            FROM FlashSales fs
            JOIN Products p ON fs.ProductId = p.ProductId
            WHERE fs.ProductId = @ProductId 
            AND fs.IsActive = 1
            AND fs.StartTime <= GETDATE() 
            AND fs.EndTime >= GETDATE()
            AND p.Quantity > 0";

            using var connection = new SqlConnection(_dbKey);
            await connection.OpenAsync();

            var count = await connection.ExecuteScalarAsync<int>(query, new { ProductId = productId });
            return count > 0;
        }

        public async Task<bool> ReduceProductStockAsync(int productId, int quantity)
        {
            var query = @"
            UPDATE Products 
            SET Quantity = Quantity - @Quantity
            WHERE ProductId = @ProductId AND Quantity >= @Quantity";

            using var connection = new SqlConnection(_dbKey);
            await connection.OpenAsync();

            var affectedRows = await connection.ExecuteAsync(query, new
            {
                ProductId = productId,
                Quantity = quantity
            });

            return affectedRows > 0;
        }

        public async Task StopFlashSaleIfNeededAsync(int productId)
        {
            var query = @"
            SELECT FlashSaleId 
            FROM FlashSales
            WHERE ProductId = @ProductId AND IsActive = 1 
            AND EndTime >= GETDATE()";

            using var connection = new SqlConnection(_dbKey);
            await connection.OpenAsync();

            var flashSaleId = await connection.ExecuteScalarAsync<int?>(query, new { ProductId = productId });

            if (flashSaleId.HasValue)
            {
                var stopQuery = @"UPDATE FlashSales SET IsActive = 0 WHERE FlashSaleId = @FlashSaleId";
                await connection.ExecuteAsync(stopQuery, new { FlashSaleId = flashSaleId.Value });
            }
        }
    }

}
