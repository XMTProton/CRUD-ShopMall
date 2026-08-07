using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ShopMall.Interfaces;
using ShopMall.Models;
using Microsoft.AspNetCore.Mvc;
using System.Data;

namespace ShopMall.Services
{
    public class ProductService : IProductService
    {
        private readonly string _dbKey;
        private readonly IFileService _fileService;

        public ProductService(IConfiguration configuration, IFileService fileService)
        {
            _dbKey = configuration.GetConnectionString("DefaultConnection");
            _fileService = fileService;
        }

        // Get All Products
        public async Task<IEnumerable<Product>> GetAllProductsAsync()
        {
            var query = "SELECT ProductId, ProductName, DescriptionProduct, Quantity, Price, Category FROM Products";
            using var connection = new SqlConnection(_dbKey);
            await connection.OpenAsync();
            var products = await connection.QueryAsync<Product>(query);
            return products;
        }



        public async Task<List<Product>> GetProductsAsync()
        {
            var productQuery = @"
                                SELECT 
                                    Products.ProductId, 
                                    Products.ProductName, 
                                    Products.DescriptionProduct, 
                                    Products.Quantity, 
                                    Products.Price, 
                                    Products.Category
                                FROM Products
                                ORDER BY Products.ProductId;";

            await using var connection = new SqlConnection(_dbKey);
            await connection.OpenAsync();

            var products = (await connection.QueryAsync<Product>(productQuery)).AsList();

            if (!products.Any())
            {
                return new List<Product>();
            }

            var productImagesQuery = @"
                                    SELECT 
                                        Id
                                        ProductId, 
                                        ImageName, 
                                        ImageType, 
                                        OrderImage
                                    FROM ProductImages
                                    WHERE ProductId IN @ProductIds;";

            var productImages = await connection.QueryAsync<ProductImage>(
                productImagesQuery,
                new { ProductIds = products.Select(p => p.ProductId).ToList() }
            );

            var productDictionary = products.ToDictionary(p => p.ProductId, p =>
            {
                p.ProductImages = new List<ProductImage>();
                return p;
            });

            foreach (var image in productImages)
            {
                if (productDictionary.TryGetValue(image.ProductId, out var product))
                {
                    product.ProductImages.Add(image);
                }
            }

            return products;
        }

        public async Task<PaginatedResponse<Product>> SearchProductsByNameAsync(string name, int pageNumber, int pageSize)
        {
            var offset = (pageNumber - 1) * pageSize;

            var productQuery = @"
            SELECT 
            Products.ProductId, Products.ProductName, Products.DescriptionProduct, Products.Quantity, Products.Price, Products.Category
            FROM Products
            WHERE Products.ProductName LIKE @Name
            ORDER BY Products.ProductId
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

            using var connection = new SqlConnection(_dbKey);
            await connection.OpenAsync();

            var products = await connection.QueryAsync<Product>(
                productQuery,
                new { Name = "%" + name + "%", Offset = offset, PageSize = pageSize }
            );

            var productImagesQuery = @"
            SELECT ProductId, ImageName, ImageType, OrderImage
            FROM ProductImages
            WHERE ProductId IN @ProductIds;";

            var productImages = await connection.QueryAsync<ProductImage>(
                productImagesQuery,
                new { ProductIds = products.Select(p => p.ProductId) }
            );

            var productDictionary = products.ToDictionary(p => p.ProductId, p =>
            {
                p.ProductImages = new List<ProductImage>();
                return p;
            });

            foreach (var image in productImages)
            {
                if (productDictionary.ContainsKey(image.ProductId))
                {
                    productDictionary[image.ProductId].ProductImages.Add(image);
                }
            }

            var totalCountQuery = "SELECT COUNT(*) FROM Products WHERE ProductName LIKE @Name";
            var totalCount = await connection.ExecuteScalarAsync<int>(totalCountQuery, new { Name = "%" + name + "%" });

            var paginatedResponse = new PaginatedResponse<Product>
            {
                Items = products.ToList(),
                TotalCount = totalCount,
                PageSize = pageSize,
                PageNumber = pageNumber
            };

            return paginatedResponse;
        }


        public async Task<PaginatedResponse<Product>> GetAllProductsAsync(int pageNumber, int pageSize)
        {
            var offset = (pageNumber - 1) * pageSize;

            var productQuery = @"
            SELECT 
            Products.ProductId, Products.ProductName, Products.DescriptionProduct, Products.Quantity, Products.Price, Products.Category
            FROM Products
            ORDER BY Products.ProductId 
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

            using var connection = new SqlConnection(_dbKey);
            await connection.OpenAsync();

            var products = await connection.QueryAsync<Product>(
                productQuery,
                new { Offset = offset, PageSize = pageSize }
            );

            var productImagesQuery = @"
            SELECT ProductId, ProductId, ImageName, ImageType, OrderImage
            FROM ProductImages
            WHERE ProductId IN @ProductIds;";

            var productImages = await connection.QueryAsync<ProductImage>(
                productImagesQuery,
                new { ProductIds = products.Select(p => p.ProductId) }
            );

            var productDictionary = products.ToDictionary(p => p.ProductId, p =>
            {
                p.ProductImages = new List<ProductImage>();
                return p;
            });

            foreach (var image in productImages)
            {
                if (productDictionary.ContainsKey(image.ProductId))
                {
                    productDictionary[image.ProductId].ProductImages.Add(image);
                }
            }

            var totalCountQuery = "SELECT COUNT(*) FROM Products";
            var totalCount = await connection.ExecuteScalarAsync<int>(totalCountQuery);

            var paginatedResponse = new PaginatedResponse<Product>
            {
                Items = products.ToList(),
                TotalCount = totalCount,
                PageSize = pageSize,
                PageNumber = pageNumber
            };

            return paginatedResponse;
        }

        public async Task<Product> GetProductByIdAsync(int id)
        {
            var query = @"
                        SELECT 
                            p.ProductId, p.ProductName, p.DescriptionProduct, p.Quantity, p.Price, p.Category,
                            pi.Id, pi.ProductId, pi.ImageName, pi.ImageType, pi.OrderImage,
                            fs.FlashSaleId, fs.ProductId, fs.FS_Quantity, fs.FS_Price, fs.StartTime, fs.EndTime
                        FROM Products p
                        LEFT JOIN ProductImages pi ON p.ProductId = pi.ProductId
                        LEFT JOIN FlashSales fs ON p.ProductId = fs.ProductId
                        WHERE p.ProductId = @ProductId";

            using var connection = new SqlConnection(_dbKey);
            await connection.OpenAsync();

            var productDictionary = new Dictionary<int, Product>();

            var products = await connection.QueryAsync<Product, ProductImage, FlashSale, Product>(
                query,
                (product, image, flashSale) =>
                {
                    if (!productDictionary.TryGetValue(product.ProductId, out var productEntry))
                    {
                        productEntry = product;
                        productEntry.ProductImages = new List<ProductImage>();
                        productEntry.FlashSale = flashSale;
                        productDictionary.Add(product.ProductId, productEntry);
                    }

                    if (image != null && image.Id > 0)
                    {
                        productEntry.ProductImages.Add(image);
                    }

                    return productEntry;
                },
                new { ProductId = id },
                splitOn: "Id,FlashSaleId"
            );

            // คืนค่าผลลัพธ์ที่ได้จากการ Query
            return productDictionary.Values.FirstOrDefault();
        }


        // Create Product with Images
        public async Task<Product> CreateProductAsync(Product product)
        {
            using var connection = new SqlConnection(_dbKey);
            await connection.OpenAsync();

            using var transaction = connection.BeginTransaction();

            try
            {
                var query = "INSERT INTO dbo.Products (ProductName, DescriptionProduct, Quantity, Price, Category) " +
                            "VALUES (@ProductName, @DescriptionProduct, @Quantity, @Price, @Category); " +
                            "SELECT CAST(SCOPE_IDENTITY() AS INT);";

                var productId = await connection.QuerySingleAsync<int>(query, new
                {
                    product.ProductName,
                    product.DescriptionProduct,
                    product.Quantity,
                    product.Price,
                    product.Category
                }, transaction);

                product.ProductId = productId;

                if (product.ProductImages?.Any() == true)
                {
                    var imageTable = new DataTable();
                    imageTable.Columns.Add("ProductId", typeof(int));
                    imageTable.Columns.Add("ImageName", typeof(string));
                    imageTable.Columns.Add("ImageType", typeof(string));
                    imageTable.Columns.Add("OrderImage", typeof(int));

                    int orderImage = 1;

                    foreach (var image in product.ProductImages)
                    {
                        var imageType = string.IsNullOrEmpty(image.ImageType) ? "Preview" : image.ImageType;
                        imageTable.Rows.Add(productId, image.ImageName, imageType, imageType == "Main" ? (int?)null : orderImage);

                        if (imageType != "Main") orderImage++;
                    }

                    using var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default, transaction)
                    {
                        DestinationTableName = "dbo.ProductImages"
                    };

                    await bulkCopy.WriteToServerAsync(imageTable);
                }

                transaction.Commit();

                return product;
            }
            catch (Exception ex)
            { 
                transaction.Rollback();
                throw;
            }
        }

        public async Task<Product> UpdateProductAsync(Product product)
        {
            var query = @"
            UPDATE Products
            SET ProductName = @ProductName,
                DescriptionProduct = @DescriptionProduct,
                Quantity = @Quantity,
                Price = @Price,
                Category = @Category
            WHERE ProductId = @ProductId;";

            using var connection = new SqlConnection(_dbKey);
            await connection.OpenAsync();

            try
            {
                await connection.ExecuteAsync(query, new
                {
                    product.ProductName,
                    product.DescriptionProduct,
                    product.Quantity,
                    product.Price,
                    product.Category,
                    product.ProductId
                });

                return product;
            }
            catch (Exception ex)
            {
                // คุณอาจจะใส่ logging ที่นี่ด้วยถ้าจำเป็น
                throw;
            }
        }

        // Delete Product
        public async Task DeleteProductAsync(Product product)
        {
            var query = "DELETE FROM Products WHERE ProductId = @ProductId";
            using var connection = new SqlConnection(_dbKey);
            await connection.OpenAsync();

            var result = await connection.ExecuteAsync(query, new { ProductId = product.ProductId });
            if (result == 0)
            {
                throw new Exception($"No product found with Id {product.ProductId} to delete.");
            }
        }

        // Find Product by ID
        public async Task<Product?> FindProductByIdAsync(int id)
        {
            var query = "SELECT * FROM Products WHERE ProductId = @ProductId";
            using var connection = new SqlConnection(_dbKey);
            await connection.OpenAsync();
            var product = await connection.QuerySingleOrDefaultAsync<Product>(query, new { ProductId = id });
            return product;
        }

        // Delete All Products
        public async Task<bool> DeleteAllProductsAsync()
        {
            var query = "SELECT ProductId FROM Products"; // ดึงข้อมูล id ของสินค้าทั้งหมด
            using var connection = new SqlConnection(_dbKey);
            await connection.OpenAsync();
            var products = await connection.QueryAsync<int>(query);

            if (products == null || !products.Any())
            {
                return false;
            }

            foreach (var productId in products)
            {
                var imagesQuery = "SELECT ImageName FROM ProductImages WHERE ProductId = @ProductId";
                var images = await connection.QueryAsync<string>(imagesQuery, new { ProductId = productId });

                foreach (var imageName in images)
                {
                    try
                    {
                        _fileService.DeleteFile(imageName);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error deleting image {imageName}: {ex.Message}");
                    }
                }
            }
            var deleteQuery = "DELETE FROM Products";
            var result = await connection.ExecuteAsync(deleteQuery);
            return result > 0;
        }

        // Get Images by ProductId
        public async Task<IEnumerable<ProductImage>> GetProductImagesByProductIdAsync(int productId)
        {
            var query = "SELECT ProductId, ProductId, ImageName, ImageType, OrderImage FROM ProductImages WHERE ProductId = @ProductId";
            using var connection = new SqlConnection(_dbKey);
            await connection.OpenAsync();
            var productImages = await connection.QueryAsync<ProductImage>(query, new { ProductId = productId });
            return productImages;
        }

        // Create Product Image
        public async Task<ProductImage> CreateProductImageAsync(ProductImage productImage)
        {
            var imageType = string.IsNullOrEmpty(productImage.ImageType) ? "Preview" : productImage.ImageType;

            var query = "INSERT INTO ProductImages (ProductId, ImageName, ImageType, OrderImage) " +
                        "VALUES (@ProductId, @ImageName, @ImageType, @OrderImage); " +
                        "SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using var connection = new SqlConnection(_dbKey);
            await connection.OpenAsync();
            var id = await connection.QuerySingleAsync<int>(query, new
            {
                productImage.ProductId,
                productImage.ImageName,
                ImageType = imageType,
                productImage.OrderImage
            });

            productImage.Id = id;
            return productImage;
        }

        // Sort ราคาต่ำ-สูง และ ราคาสูง-ต่ำของทุก page
        public async Task<PaginatedResponse<Product>> SearchProductsByPriceRangeAsync(
            decimal minPrice,
            decimal maxPrice,
            int pageNumber,
            int pageSize,
            string sortOrder = "none",
            string category = "all")
        {
            var offset = (pageNumber - 1) * pageSize;

            string categoryFilterClause = category.ToLower() == "all"
                ? ""
                : "AND Category = @Category";

            string orderByClause = string.IsNullOrEmpty(sortOrder) || sortOrder.ToLower() == "none"
                ? "ORDER BY ProductId"
                : sortOrder.ToLower() == "desc"
                    ? "ORDER BY Price DESC"
                    : "ORDER BY Price ASC";

            var productQuery = $@"
            SELECT * 
            FROM Products 
            WHERE Price BETWEEN @MinPrice AND @MaxPrice
            {categoryFilterClause}
            {orderByClause}
            OFFSET @Offset ROWS 
            FETCH NEXT @PageSize ROWS ONLY;
            ";

            var parameters = new
            {
                MinPrice = minPrice,
                MaxPrice = maxPrice,
                Offset = offset,
                PageSize = pageSize,
                Category = category
            };

            using var connection = new SqlConnection(_dbKey);
            await connection.OpenAsync();

            // ดึงข้อมูลสินค้า
            var products = await connection.QueryAsync<Product>(productQuery, parameters);

            // ดึงข้อมูลภาพสินค้า
            var productImagesQuery = @"
            SELECT Id, ProductId, ImageName, ImageType, OrderImage
            FROM ProductImages
            WHERE ProductId IN @ProductIds;
            ";

            var productImages = await connection.QueryAsync<ProductImage>(
                productImagesQuery,
                new { ProductIds = products.Select(p => p.ProductId) }
            );

            // สร้าง Dictionary สำหรับจัดเก็บสินค้าและภาพ
            var productDictionary = products.ToDictionary(p => p.ProductId, p =>
            {
                p.ProductImages = new List<ProductImage>();
                return p;
            });

            foreach (var image in productImages)
            {
                if (productDictionary.ContainsKey(image.ProductId))
                {
                    productDictionary[image.ProductId].ProductImages.Add(image);
                }
            }

            // ดึงข้อมูล Flash Sale ที่เกี่ยวข้องกับสินค้าที่ค้นหา
            var flashSaleQuery = @"
            SELECT fs.FlashSaleId, fs.ProductId, fs.FS_Quantity, fs.FS_Price, fs.StartTime, fs.EndTime
            FROM FlashSales fs
            WHERE fs.ProductId IN @ProductIds;
            ";

            var flashSales = await connection.QueryAsync<FlashSale>(
                flashSaleQuery,
                new { ProductIds = products.Select(p => p.ProductId) }
            );

            // เชื่อมโยง Flash Sale เข้ากับสินค้า
            foreach (var flashSale in flashSales)
            {
                if (productDictionary.ContainsKey(flashSale.ProductId)) // ใช้ ProductId แทน Id
                {
                    productDictionary[flashSale.ProductId].FlashSale = flashSale;
                }
            }

            // คำนวณจำนวนสินค้าทั้งหมด
            var totalCountQuery = $@"
            SELECT COUNT(*) 
            FROM Products 
            WHERE Price BETWEEN @MinPrice AND @MaxPrice
            {categoryFilterClause};
            ";

            var totalCount = await connection.ExecuteScalarAsync<int>(totalCountQuery, parameters);

            // สร้าง PaginatedResponse ที่รวมข้อมูล Flash Sale
            return new PaginatedResponse<Product>
            {
                Items = productDictionary.Values.ToList(),
                TotalCount = totalCount,
                PageSize = pageSize,
                PageNumber = pageNumber
            };
        }


        // Import CSV to Products
        public async Task<IActionResult> ImportCsvWithId(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return new BadRequestObjectResult("No file uploaded.");
            }

            DataTable dt = new DataTable();
            dt.Columns.Add("ProductName", typeof(string));
            dt.Columns.Add("DescriptionProduct", typeof(string));
            dt.Columns.Add("Quantity", typeof(int));
            dt.Columns.Add("Price", typeof(int));
            dt.Columns.Add("Category", typeof(string));

            using (var stream = new StreamReader(file.OpenReadStream()))
            {
                bool isFirstLine = true;

                while (!stream.EndOfStream)
                {
                    var line = stream.ReadLine();
                    var values = line.Split(',');

                    if (isFirstLine)
                    {
                        isFirstLine = false;
                        continue;
                    }

                    if (values.Length >= 5)
                    {
                        dt.Rows.Add(
                            string.IsNullOrWhiteSpace(values[0]) ? DBNull.Value : (object)values[0],
                            string.IsNullOrWhiteSpace(values[1]) ? DBNull.Value : (object)values[1],
                            int.TryParse(values[2], out int quantity) ? (object)quantity : DBNull.Value,
                            int.TryParse(values[3], out int price) ? (object)price : DBNull.Value,
                            string.IsNullOrWhiteSpace(values[4]) ? DBNull.Value : (object)values[4]
                        );
                    }
                    else
                    {
                        Console.WriteLine($"Skipping incomplete line: {line}");
                    }
                }
            }

            using (var connection = new SqlConnection(_dbKey))
            {
                await connection.OpenAsync();

                try
                {
                    var query = "INSERT INTO Products (ProductName, DescriptionProduct, Quantity, Price, Category) " +
                                "VALUES (@ProductName, @DescriptionProduct, @Quantity, @Price, @Category)";

                    foreach (DataRow row in dt.Rows)
                    {
                        await connection.ExecuteAsync(query, new
                        {
                            ProductName = row["ProductName"] == DBNull.Value ? null : row["ProductName"].ToString(),
                            DescriptionProduct = row["DescriptionProduct"] == DBNull.Value ? null : row["DescriptionProduct"].ToString(),
                            Quantity = row["Quantity"] == DBNull.Value ? 0 : Convert.ToInt32(row["Quantity"]),
                            Price = row["Price"] == DBNull.Value ? 0 : Convert.ToInt32(row["Price"]),
                            Category = row["Category"] == DBNull.Value ? null : row["Category"].ToString()
                        });
                    }

                    return new OkObjectResult("Data imported successfully.");
                }
                catch (Exception ex)
                {
                    return new BadRequestObjectResult($"Error: {ex.Message}");
                }
            }
        }

    }
}
