using Microsoft.AspNetCore.Mvc;
using ShopMall.Models;
using ShopMall.Models.DTO;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ShopMall.Interfaces
{
    public interface IProductService
    {
        //Get All Products
        Task<List<Product>> GetProductsAsync();
        Task<IEnumerable<Product>> GetAllProductsAsync();

        // Splite paginations
        Task<PaginatedResponse<Product>> SearchProductsByNameAsync(string name, int pageNumber, int pageSize);
        Task<PaginatedResponse<Product>> GetAllProductsAsync(int pageNumber, int pageSize);

        // Create and Update Products
        Task<Product> GetProductByIdAsync(int id);
        Task<Product> CreateProductAsync(Product product);
        Task<Product> UpdateProductAsync(Product product);

        // Delete
        Task DeleteProductAsync(Product product);
        Task<Product?> FindProductByIdAsync(int id);
        Task<bool> DeleteAllProductsAsync();

        // Create Image
        Task<ProductImage> CreateProductImageAsync(ProductImage productImage);
        Task<IEnumerable<ProductImage>> GetProductImagesByProductIdAsync(int productId);

        // SearchProducts
        Task<PaginatedResponse<Product>> SearchProductsByPriceRangeAsync(decimal minPrice,decimal maxPrice,int pageNumber,int pageSize,string sortOrder = "asc",string category="all");

        // File CSV Products
        Task<IActionResult> ImportCsvWithId(IFormFile file);

    }
}
