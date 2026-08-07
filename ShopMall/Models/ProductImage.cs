using System.ComponentModel.DataAnnotations;

namespace ShopMall.Models
{
    public class ProductImage
    {
        public int Id { get; set; }

        public int ProductId { get; set; }

        [Required]
        [MaxLength(50)]
        public string ImageName { get; set; }

        [Required]
        [MaxLength(50)]
        public string ImageType { get; set; }

        public int? OrderImage { get; set; }

    }
}
