namespace ShopMall.Models
{
    public class OrderItem
    {
        public int OrderId { get; set; }
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public string? ProductName { get; set; }
        public int? FlashSaleId { get; set; }
        public int? FS_Price { get; set; }
        public int? Price { get; set; }
        public int? UnitPrice { get; set; }
        public int? SubtotalAmount { get; set; }
        public ProductImage? ProductImage { get; set; }
    }
}
