using System.ComponentModel.DataAnnotations;

namespace ShopMall.Models.DTO
{
    public class ProductDTO
    {
        [Required]
        [MaxLength(100)]
        public string? ProductName { get; set; }

        [Required]
        [MaxLength(350)]
        public string DescriptionProduct { get; set; }

        [Required]
        public int Quantity { get; set; }

        [Required]
        public int Price { get; set; }

        [Required]
        public string Category { get; set; }

        public IFormFile MainImageFile { get; set; }

        public List<IFormFile> ImageFiles { get; set; }

    }

    public class ProductUpdateDTO
    {
        [Required]
        public int Id { get; set; }

        [Required]
        [MaxLength(30)]
        public string? ProductName { get; set; }

        [Required]
        [MaxLength(50)]
        public string DescriptionProduct { get; set; }

        [Required]
        public int Quantity { get; set; }

        [Required]
        public int Price { get; set; }

        [Required]
        public string Category { get; set; }

    }
}
