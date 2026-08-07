namespace ShopMall.Models
{
    public class Order
    {
        public int OrderId { get; set; }
        public Guid UserId { get; set; }
        public DateTime Datetime { get; set; }
        public int TotalAmount { get; set; }
        public int SubtotalAmount { get; set; }
        public int DiscountAmount { get; set; }
        public int ShippingFee { get; set; }
        public string RecipientName { get; set; }
        public string ShippingAddress { get; set; }
        public string PostalCode { get; set; }
        public string PhoneNumber { get; set; }

        public List<OrderItem> Items { get; set; } = new();
    }
}
