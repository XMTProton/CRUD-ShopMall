using ShopMall.Models;

namespace ShopMall.Interfaces
{
    public interface IOrderService
    {
        Task<IEnumerable<Order>> GetAllOrders();
        Task<Order?> GetOrderById(int orderId);
        Task<IEnumerable<Order>> GetOrdersByUserId(Guid userId);

        //Task<int> CreateOrder(Order order);
        //Task<bool> PurchaseFromFlashSaleAsync(int productId, int quantity);
        Task<int> CreateOrderAsync(Order order);

    }
}
