using Microsoft.Data.SqlClient;
using System.Data;
using Microsoft.EntityFrameworkCore;
using ShopMall.Interfaces;
using ShopMall.Models;
using Dapper;
using Microsoft.AspNetCore.Mvc;

namespace ShopMall.Services
{
    public class ProductImageService : IProductImageService
    {
        private readonly string _dbKey;
        private readonly IFileService _fileService;

        //Get ProductImage
        public ProductImageService(IConfiguration configuration, IFileService fileService)
        {
            _dbKey = configuration.GetConnectionString("DefaultConnection");
            _fileService = fileService;
        }

        public async Task<List<ProductImage>> GetImagesByProductIdAsync(int productId)
        {
            using (IDbConnection dbConnection = new SqlConnection(_dbKey))
            {
                dbConnection.Open();
                string sql = "SELECT * FROM ProductImages WHERE ProductId = @ProductId";
                var images = await dbConnection.QueryAsync<ProductImage>(sql, new { ProductId = productId });
                return images.ToList();
            }
        }

        public async Task<ProductImage> AddProductImageAsync(ProductImage productImage)
        {
            using (IDbConnection dbConnection = new SqlConnection(_dbKey))
            {
                dbConnection.Open();
                string sql = @"
                INSERT INTO ProductImages (ProductId, ImageName, ImageType, OrderImage)
                VALUES (@ProductId, @ImageName, @ImageType, @OrderImage);
                SELECT CAST(SCOPE_IDENTITY() as int);";

                var newImageId = await dbConnection.QuerySingleAsync<int>(sql, new
                {
                    productImage.ProductId,
                    productImage.ImageName,
                    productImage.ImageType,
                    productImage.OrderImage
                });

                productImage.Id = newImageId;
                return productImage;
            }
        }

        // ลบรูปภาพตาม ImageId และลบไฟล์จากระบบไฟล์
        public async Task DeleteImageByIdAsync(int imageId)
        {
            using (IDbConnection dbConnection = new SqlConnection(_dbKey))
            {
                dbConnection.Open();

                string sql = "SELECT ImageName FROM ProductImages WHERE Id = @Id";
                var image = await dbConnection.QuerySingleOrDefaultAsync<ProductImage>(sql, new { Id = imageId });

                if (image != null)
                {
                    try
                    {
                        _fileService.DeleteFile(image.ImageName);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error deleting file: {ex.Message}");
                    }

                    sql = "DELETE FROM ProductImages WHERE Id = @Id";
                    await dbConnection.ExecuteAsync(sql, new { Id = imageId });
                }
            }
        }

        public async Task DeleteImagesByProductIdAsync(int productId)
        {
            using (IDbConnection dbConnection = new SqlConnection(_dbKey))
            {
                dbConnection.Open();

                string sql = "SELECT ImageName FROM ProductImages WHERE ProductId = @ProductId";
                var images = await dbConnection.QueryAsync<ProductImage>(sql, new { ProductId = productId });

                foreach (var image in images)
                {
                    try
                    {
                        _fileService.DeleteFile(image.ImageName);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error deleting file: {ex.Message}");
                    }
                }

                sql = "DELETE FROM ProductImages WHERE ProductId = @ProductId";
                await dbConnection.ExecuteAsync(sql, new { ProductId = productId });
            }
        }
    }
}
