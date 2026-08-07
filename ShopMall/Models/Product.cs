using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ShopMall.Models
{
    public class Product
    {
        public int ProductId { get; set; }

        [MaxLength(100)]
        public string? ProductName { get; set; }

        [MaxLength(350)]
        public string? DescriptionProduct { get; set; }

        public int Quantity { get; set; } 

        public int Price { get; set; }

        public string Category { get; set; }

        public List<ProductImage>? ProductImages { get; set; } = new();
        public FlashSale? FlashSale { get; set; }
        public OrderItem? OrderItem { get; set; }

    }
}
