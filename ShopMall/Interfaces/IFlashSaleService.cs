using ShopMall.Models;

namespace ShopMall.Interfaces
{
    public interface IFlashSaleService
    {
        // Get Flash sell Products

        Task<IEnumerable<FlashSale>> FlashSale();
        Task<PaginatedResponse<FlashSale>> GetPaginatedFlashSalesAsync(int pageNumber, int pageSize);
        Task<PaginatedResponse<FlashSale>> GetPaginatedActiveFlashSalesAsync(int pageNumber, int pageSize);
        Task<PaginatedResponse<FlashSale>> SearchFlashSalesAsync(string name, int pageNumber, int pageSize);
        // Get Flash sale by Id
        Task<FlashSale?> GetFlashSaleByIdAsync(int flashSaleId);
        // Create Flash sale Products
        Task<FlashSale> CreateFlashSaleAsync(FlashSale FlashSale);

        //ตรวจสอบราคา flash sale
        Task<bool> IsFlashSaleOverlappingAsync(int productId, DateTime startTime, DateTime endTime);
        Task<FlashSale> UpdateFlashSaleAsync(int id, FlashSale flashSale);
        Task<bool> DeleteFlashSaleAsync(int id);
    }
}
