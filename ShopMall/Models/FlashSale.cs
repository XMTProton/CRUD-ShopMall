using System.ComponentModel.DataAnnotations;

namespace ShopMall.Models
{
    public class FlashSale
    {
        public int FlashSaleId { get; set; }
        public int ProductId { get; set; }
        public int FS_Quantity { get; set; }
        public int FS_Price { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public Product? Product { get; set; }
        public bool IsActive => StartTime <= DateTime.Now && EndTime >= DateTime.Now;
    }
}
