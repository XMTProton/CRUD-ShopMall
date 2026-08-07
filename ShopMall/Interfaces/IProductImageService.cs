using Microsoft.AspNetCore.Mvc;
using ShopMall.Models;

namespace ShopMall.Interfaces
{
    public interface IProductImageService
    {
        Task<List<ProductImage>> GetImagesByProductIdAsync(int productId);
        Task<ProductImage> AddProductImageAsync(ProductImage productImage);
        
        Task DeleteImageByIdAsync(int imageId);
        Task DeleteImagesByProductIdAsync(int productId);
    }
}
