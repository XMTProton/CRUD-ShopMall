using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Identity.Client;
using ShopMall.Interfaces;
using ShopMall.Models;

namespace ShopMall.Services
{
    public class FlashSaleService : IFlashSaleService
    {
        private readonly string _dbKey;

        public FlashSaleService(IConfiguration configuration)
        {
            _dbKey = configuration.GetConnectionString("DefaultConnection");
        }

        public async Task<IEnumerable<FlashSale>> FlashSale()
        {
            var query = @"
                SELECT 
                    fs.FlashSaleId,
                    fs.ProductId,
                    fs.FS_Quantity,
                    fs.FS_Price,
                    fs.StartTime,
                    fs.EndTime,
                    p.ProductId,
                    p.ProductName,
                    p.DescriptionProduct,
                    p.Price,
                    p.Quantity,
                    p.Category,
                    pi.Id,
                    pi.ProductId,
                    pi.ImageName,
                    pi.ImageType,
                    pi.OrderImage
                FROM FlashSales fs
                LEFT JOIN Products p ON fs.ProductId = p.ProductId
                LEFT JOIN ProductImages pi ON p.ProductId = pi.ProductId
                WHERE fs.StartTime <= GETDATE() AND fs.EndTime >= GETDATE();";

            using var connection = new SqlConnection(_dbKey);
            await connection.OpenAsync();

            var flashSaleDict = new Dictionary<int, FlashSale>();

            var flashSales = await connection.QueryAsync<FlashSale, Product, ProductImage, FlashSale>(query,
                (flashSale, product, productImage) =>
                {
                    if (!flashSaleDict.TryGetValue(flashSale.FlashSaleId, out var existingFlashSale))
                    {
                        flashSale.Product = product;
                        flashSale.Product.ProductImages = new List<ProductImage>();
                        flashSaleDict.Add(flashSale.FlashSaleId, flashSale);
                        existingFlashSale = flashSale;
                    }

                    if (productImage != null)
                    {
                        existingFlashSale.Product.ProductImages.Add(productImage);
                    }

                    return existingFlashSale;
                },
                splitOn: "ProductId,Id");

            return flashSaleDict.Values;
        }

        public async Task<PaginatedResponse<FlashSale>> GetPaginatedFlashSalesAsync(int pageNumber, int pageSize)
        {
            var offset = (pageNumber - 1) * pageSize;

            var mainQuery = @"
            SELECT 
                fs.FlashSaleId,
                fs.ProductId,
                fs.FS_Quantity,
                fs.FS_Price,
                fs.StartTime,
                fs.EndTime,
                p.ProductId,
                p.ProductName,
                p.DescriptionProduct,
                p.Price,
                p.Quantity,
                p.Category
            FROM FlashSales fs
            LEFT JOIN Products p ON fs.ProductId = p.ProductId
            WHERE fs.StartTime <= GETDATE() AND fs.EndTime >= GETDATE()
            ORDER BY fs.StartTime
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

                var countQuery = @"
            SELECT COUNT(*) 
            FROM FlashSales 
            WHERE StartTime <= GETDATE() AND EndTime >= GETDATE();";

            using var connection = new SqlConnection(_dbKey);
            await connection.OpenAsync();

            // 1. ดึง FlashSales + Products
            var flashSales = await connection.QueryAsync<FlashSale, Product, FlashSale>(
                mainQuery,
                (fs, product) =>
                {
                    fs.Product = product;
                    return fs;
                },
                new { Offset = offset, PageSize = pageSize },
                splitOn: "ProductId"
            );

            // 2. ดึงภาพของสินค้า
            var productIds = flashSales.Select(f => f.Product.ProductId).Distinct().ToList();

            var imageQuery = @"
            SELECT Id, ProductId, ImageName, ImageType, OrderImage
            FROM ProductImages
            WHERE ProductId IN @ProductIds;";

            var images = await connection.QueryAsync<ProductImage>(imageQuery, new { ProductIds = productIds });

            var imageLookup = images.ToLookup(img => img.ProductId);

            foreach (var fs in flashSales)
            {
                fs.Product.ProductImages = imageLookup[fs.Product.ProductId].ToList();
            }

            var totalCount = await connection.ExecuteScalarAsync<int>(countQuery);

            return new PaginatedResponse<FlashSale>
            {
                Items = flashSales.ToList(),
                TotalCount = totalCount,
                PageSize = pageSize,
                PageNumber = pageNumber
            };
        }


        public async Task<PaginatedResponse<FlashSale>> GetPaginatedActiveFlashSalesAsync(int pageNumber, int pageSize)
        {
            var offset = (pageNumber - 1) * pageSize;

            var query = @"
            SELECT 
                fs.FlashSaleId,
                fs.ProductId,
                fs.FS_Quantity,
                fs.FS_Price,
                fs.StartTime,
                fs.EndTime,
                p.ProductId,
                p.ProductName,
                p.DescriptionProduct,
                p.Quantity,
                p.Price,
                p.Category
            FROM FlashSales fs
            LEFT JOIN Products p ON fs.ProductId = p.ProductId
            ORDER BY fs.StartTime
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

            var countQuery = @"SELECT COUNT(*) FROM FlashSales;";

            using var connection = new SqlConnection(_dbKey);
            await connection.OpenAsync();

            var flashSales = await connection.QueryAsync<FlashSale, Product, FlashSale>(
                query,
                (flashSale, product) =>
                {
                    flashSale.Product = product;
                    return flashSale;
                },
                new { Offset = offset, PageSize = pageSize },
                splitOn: "ProductId"
            );

            var productIds = flashSales.Select(fs => fs.ProductId).Distinct().ToList();

            var imageQuery = @"
            SELECT Id, ProductId, ImageName, ImageType, OrderImage
            FROM ProductImages
            WHERE ProductId IN @ProductIds;";

            var images = await connection.QueryAsync<ProductImage>(imageQuery, new { ProductIds = productIds });

            var flashSaleDict = flashSales.ToDictionary(fs => fs.FlashSaleId, fs =>
            {
                fs.Product.ProductImages = new List<ProductImage>();
                return fs;
            });

            foreach (var image in images)
            {
                foreach (var fs in flashSaleDict.Values)
                {
                    if (fs.Product.ProductId == image.ProductId)
                    {
                        fs.Product.ProductImages.Add(image);
                    }
                }
            }

            var totalCount = await connection.ExecuteScalarAsync<int>(countQuery);

            return new PaginatedResponse<FlashSale>
            {
                Items = flashSaleDict.Values.ToList(),
                TotalCount = totalCount,
                PageSize = pageSize,
                PageNumber = pageNumber
            };
        }

        // Get Flash Sale By Id
        public async Task<FlashSale?> GetFlashSaleByIdAsync(int flashSaleId)
        {
            var query = @"
                SELECT 
                fs.FlashSaleId, fs.ProductId, fs.FS_Quantity, fs.FS_Price, fs.StartTime, fs.EndTime,
                p.ProductId, p.ProductName, p.DescriptionProduct, p.Quantity, p.Price, p.Category
                FROM FlashSales fs
                LEFT JOIN Products p ON fs.ProductId = p.ProductId
                WHERE fs.FlashSaleId = @Id";

            using var connection = new SqlConnection(_dbKey);
            await connection.OpenAsync();

            var result = await connection.QueryAsync<FlashSale, Product, FlashSale>(
                query,
                (fs, product) =>
                {
                    fs.Product = product;
                    return fs;
                },
                new { Id = flashSaleId },
                splitOn: "ProductId"
            );

            return result.FirstOrDefault();
        }

        public async Task<PaginatedResponse<FlashSale>> SearchFlashSalesAsync(string name, int pageNumber, int pageSize)
        {
            var offset = (pageNumber - 1) * pageSize;

            // ดึงข้อมูล Flash Sale
            var flashSaleQuery = @"
            SELECT 
            fs.FlashSaleId, fs.ProductId, fs.FS_Quantity, fs.FS_Price, fs.StartTime, fs.EndTime,
            p.ProductId, p.ProductName, p.DescriptionProduct, p.Quantity, p.Price, p.Category
            FROM FlashSales fs
            LEFT JOIN Products p ON fs.ProductId = p.ProductId
            WHERE p.ProductName LIKE @Name
            ORDER BY fs.StartTime
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

            using var connection = new SqlConnection(_dbKey);
            await connection.OpenAsync();

            var flashSales = await connection.QueryAsync<FlashSale, Product, FlashSale>(
                flashSaleQuery,
                (flashSale, product) =>
                {
                    flashSale.Product = product;
                    return flashSale;
                },
                new { Name = "%" + name + "%", Offset = offset, PageSize = pageSize },
                splitOn: "ProductId"
            );

            // ดึงข้อมูล ProductImages สำหรับ Flash Sale
            var productIds = flashSales.Select(fs => fs.ProductId).Distinct().ToList();
            var productImagesQuery = @"
            SELECT pi.Id ,pi.ProductId, pi.ImageName, pi.ImageType, pi.OrderImage
            FROM ProductImages pi
            WHERE pi.ProductId IN @ProductIds;";

            var productImages = await connection.QueryAsync<ProductImage>(
                productImagesQuery,
                new { ProductIds = productIds }
            );

            // สร้าง dictionary สำหรับเก็บข้อมูล Flash Sale และเชื่อมโยงกับรูปภาพ
            var flashSaleDictionary = flashSales.ToDictionary(fs => fs.FlashSaleId, fs =>
            {
                fs.Product.ProductImages = new List<ProductImage>();
                return fs;
            });

            // เชื่อมโยงรูปภาพกับ Flash Sale
            foreach (var image in productImages)
            {
                foreach (var flashSale in flashSaleDictionary.Values)
                {
                    if (flashSale.Product.ProductId == image.ProductId)
                    {
                        flashSale.Product.ProductImages.Add(image);
                    }
                }
            }

            // คำนวณจำนวนทั้งหมด (รวม Flash Sale ทั้งหมดที่ตรงกับเงื่อนไข)
            var totalCountQuery = @"
            SELECT COUNT(*)
            FROM FlashSales fs
            LEFT JOIN Products p ON fs.ProductId = p.ProductId
            WHERE p.ProductName LIKE @Name";

            var totalCount = await connection.ExecuteScalarAsync<int>(totalCountQuery, new { Name = "%" + name + "%" });

            // ส่งข้อมูลในรูปแบบ PaginatedResponse
            var paginatedResponse = new PaginatedResponse<FlashSale>
            {
                Items = flashSaleDictionary.Values.ToList(),
                TotalCount = totalCount,
                PageSize = pageSize,
                PageNumber = pageNumber
            };

            return paginatedResponse;
        }


        public async Task<FlashSale> CreateFlashSaleAsync(FlashSale flashSale)
        {
            // ตรวจสอบสินค้าที่มีในสต็อกว่าพอหรือไม่
            bool isStockSufficient = await IsStockSufficientAsync(flashSale.ProductId, flashSale.FS_Quantity);
            if (!isStockSufficient)
            {
                throw new Exception("สินค้าคงเหลือไม่เพียงพอสำหรับ Flash Sale นี้");
            }

            // ตรวจสอบว่า Flash Sale ซ้อนทับกันหรือไม่
            bool isOverlapping = await IsFlashSaleOverlappingAsync(flashSale.ProductId, flashSale.StartTime, flashSale.EndTime);
            if (isOverlapping)
            {
                throw new Exception("Flash Sale นี้ทับซ้อนกับช่วงเวลาที่มีอยู่");
            }

            using var connection = new SqlConnection(_dbKey);
            await connection.OpenAsync();

            using var transaction = connection.BeginTransaction();

            try
            {
                var query = @"INSERT INTO dbo.FlashSales (ProductId, FS_Quantity, FS_Price, StartTime, EndTime) 
                      VALUES (@ProductId, @FS_Quantity, @FS_Price, @StartTime, @EndTime)";

                await connection.ExecuteAsync(query, new
                {
                    flashSale.ProductId,
                    flashSale.FS_Quantity,
                    flashSale.FS_Price,
                    flashSale.StartTime,
                    flashSale.EndTime
                }, transaction);

                transaction.Commit();
                return flashSale;
            }
            catch (Exception)
            {
                transaction.Rollback();
                throw;
            }
        }

        // Update FlashSale
        public async Task<FlashSale> UpdateFlashSaleAsync(int id, FlashSale flashSale)
        {
            // ตรวจสอบการซ้อนทับเวลา
            bool isOverlapping = await IsFlashSaleOverlappingAsync(flashSale.ProductId, flashSale.StartTime, flashSale.EndTime);
            if (isOverlapping)
            {
                throw new Exception("FlashSale overlaps with an existing sale period for this product.");
            }

            var query = @"
            UPDATE FlashSales 
            SET FS_Quantity = @FS_Quantity, FS_Price = @FS_Price, StartTime = @StartTime, EndTime = @EndTime
            WHERE FlashSaleId = @FlashSaleId";

            using var connection = new SqlConnection(_dbKey);
            await connection.OpenAsync();
            using var transaction = connection.BeginTransaction();

            try
            {
                await connection.ExecuteAsync(query, new
                {
                    FlashSaleId = id,
                    flashSale.FS_Quantity,
                    flashSale.FS_Price,
                    flashSale.StartTime,
                    flashSale.EndTime
                }, transaction);

                transaction.Commit();
                return flashSale;
            }
            catch (Exception)
            {
                transaction.Rollback();
                throw;
            }
        }



        // Delete FlashSale
        public async Task<bool> DeleteFlashSaleAsync(int id)
        {
            var query = "DELETE FROM FlashSales WHERE FlashSaleId = @FlashSaleId";
            using var connection = new SqlConnection(_dbKey);
            await connection.OpenAsync();

            var result = await connection.ExecuteAsync(query, new { FlashSaleId = id });

            if (result == 0)
            {
                throw new Exception($"No FlashSale found with ID {id} to delete.");
            }

            return true;
        }

        public async Task<bool> IsFlashSaleOverlappingAsync(int productId, DateTime startTime, DateTime endTime)
        {
            var query = @"
                SELECT COUNT(1)
                FROM FlashSales
                WHERE ProductId = @ProductId
                AND NOT (EndTime < @StartTime OR StartTime > @EndTime)";

            using var connection = new SqlConnection(_dbKey);
            await connection.OpenAsync();

            var count = await connection.ExecuteScalarAsync<int>(query, new
            {
                ProductId = productId,
                StartTime = startTime,
                EndTime = endTime
            });

            return count > 0;
        }

        public async Task<bool> IsStockSufficientAsync(int productId, int requiredQuantity)
        {
            var query = "SELECT Quantity FROM Products WHERE ProductId = @ProductId";
            using var connection = new SqlConnection(_dbKey);
            await connection.OpenAsync();
            var stock = await connection.ExecuteScalarAsync<int>(query, new { ProductId = productId });

            return stock >= requiredQuantity;
        }

    }
}
