using Microsoft.AspNetCore.Mvc;
using ShopMall.Models;
using ShopMall.Interfaces;
using ShopMall.Models.DTO;
using ShopMall.Services;
using Microsoft.Extensions.Logging;
using CsvHelper;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using System.Xml.Linq;

namespace ShopMall.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductsController : ControllerBase
    {
        private readonly IFileService _fileService;
        private readonly IProductService _productService;
        private readonly ILogger<ProductsController> _logger;

        public ProductsController(IFileService fileService, IProductService productService, ILogger<ProductsController> logger)
        {
            _fileService = fileService;
            _productService = productService;
            _logger = logger;
        }

        // Get All Product 
        [HttpGet("all")]
        public async Task<ActionResult<List<Product>>> GetAllProducts()
        {
            try
            {
                var products = await _productService.GetProductsAsync();
                if (products == null || products.Count == 0)
                {
                    return NotFound("No products found.");
                }

                return Ok(products);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving all products.");
                return StatusCode(500, "An error occurred while retrieving products.");
            }
        }


        // Get All Products pagenition
        [HttpGet]
        public async Task<ActionResult<PaginatedResponse<Product>>> GetProducts(int pageNumber = 1, int pageSize = 10)
        {
            try
            {
                var paginatedResponse = await _productService.GetAllProductsAsync(pageNumber, pageSize);
                return Ok(paginatedResponse);
            }
            catch (Exception)
            {
                return StatusCode(500, "An error occurred while retrieving products.");
            }
        }

        // Get Product by ID
        [HttpGet("{id}")]
        public async Task<ActionResult<Product>> GetProduct(int id)
        {
            try
            {
                var product = await _productService.GetProductByIdAsync(id);
                if (product == null)
                {
                    return NotFound("Product not found.");
                }
                return Ok(product);
            }
            catch (Exception)
            {
                return StatusCode(500, "An error occurred while retrieving the product.");
            }
        }

        [HttpPost]
        public async Task<IActionResult> CreateProduct([FromForm] ProductDTO productToAdd)
        {
            try
            {
                // ตรวจสอบขนาดไฟล์
                if (productToAdd.MainImageFile?.Length > 1 * 1024 * 1024 || productToAdd.ImageFiles.Any(file => file.Length > 1 * 1024 * 1024))
                {
                    return BadRequest("File size should not exceed 1 MB");
                }

                string[] allowedFileExtensions = { ".jpg", ".jpeg", ".png" };

                var product = new Product
                {
                    ProductName = productToAdd.ProductName,
                    DescriptionProduct = productToAdd.DescriptionProduct,
                    Quantity = productToAdd.Quantity,
                    Price = productToAdd.Price,
                    Category = productToAdd.Category
                };

                var createdProduct = await _productService.CreateProductAsync(product);

                // Main Image
                if (productToAdd.MainImageFile != null)
                {
                    string mainImageName = await _fileService.SaveFileAsync(productToAdd.MainImageFile, allowedFileExtensions);
                    var productImageMain = new ProductImage
                    {
                        ProductId = createdProduct.ProductId,
                        ImageName = mainImageName,
                        ImageType = "Main",
                        OrderImage = null  // Main image ไม่มีการกำหนด OrderImage
                    };
                    await _productService.CreateProductImageAsync(productImageMain);
                }

                // Additional Preview Images with OrderImage
                int order = 1;
                foreach (var imageFile in productToAdd.ImageFiles)
                {
                    string imageName = await _fileService.SaveFileAsync(imageFile, allowedFileExtensions);
                    var productImagePreview = new ProductImage
                    {
                        ProductId = createdProduct.ProductId,
                        ImageName = imageName,
                        ImageType = "Preview",
                        OrderImage = order++
                    };

                    await _productService.CreateProductImageAsync(productImagePreview);
                }

                return CreatedAtAction(nameof(GetProduct), new { id = createdProduct.ProductId }, createdProduct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return StatusCode(500, ex.Message);
            }
        }

        /*
        //Update Products
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateProduct(int id, [FromForm] ProductUpdateDTO productToUpdate)
        {
            try
            {
                if (id != productToUpdate.Id)
                {
                    return BadRequest("The id in the URL does not match the id in the form.");
                }

                var existingProduct = await _productService.FindProductByIdAsync(id);
                if (existingProduct == null)
                {
                    return NotFound($"Product with id {id} not found.");
                }

                string oldMainImage = existingProduct.ProductImages.FirstOrDefault(img => img.ImageType == "Main")?.ImageName;

                if (productToUpdate.MainImageFile != null)
                {
                    if (productToUpdate.MainImageFile.Length > 1 * 1024 * 1024)
                    {
                        return BadRequest("Main image file size should not exceed 1MB.");
                    }

                    string newMainImageName = await _fileService.SaveFileAsync(productToUpdate.MainImageFile, new[] { ".jpg", ".jpeg", ".png" });

                    existingProduct.ProductImages = existingProduct.ProductImages.Where(img => img.ImageType != "Main").ToList(); // ลบข้อมูลเดิมที่เป็น Main
                    existingProduct.ProductImages.Add(new ProductImage { ImageName = newMainImageName, ImageType = "Main" });
                }

                if (productToUpdate.ImageFiles != null && productToUpdate.ImageFiles.Any())
                {
                    foreach (var file in productToUpdate.ImageFiles)
                    {
                        if (file.Length > 1 * 1024 * 1024)
                        {
                            return BadRequest("Image files should not exceed 1MB each.");
                        }
                    }

                    var oldPreviewImages = existingProduct.ProductImages.Where(img => img.ImageType == "Preview").ToList();
                    foreach (var oldImage in oldPreviewImages)
                    {
                        existingProduct.ProductImages.Remove(oldImage);
                        _fileService.DeleteFile(oldImage.ImageName); 
                    }

                    foreach (var file in productToUpdate.ImageFiles)
                    {
                        string newPreviewImageName = await _fileService.SaveFileAsync(file, new[] { ".jpg", ".jpeg", ".png" });
                        existingProduct.ProductImages.Add(new ProductImage { ImageName = newPreviewImageName, ImageType = "Preview" });
                    }
                }

                existingProduct.NameProduct = productToUpdate.NameProduct;
                existingProduct.DescriptionProduct = productToUpdate.DescriptionProduct;
                existingProduct.Price = productToUpdate.Price;

                var updatedProduct = await _productService.UpdateProductAsync(existingProduct);

                if (productToUpdate.MainImageFile != null && !string.IsNullOrEmpty(oldMainImage))
                {
                    _fileService.DeleteFile(oldMainImage);
                }

                return Ok(updatedProduct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while updating the product.");
            }
        }*/

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateProduct(int id, [FromBody] Product product)
        {
            if (id != product.ProductId)
            {
                return BadRequest("Product ID in the URL does not match the ID in the body.");
            }

            try
            {
                var updatedProduct = await _productService.UpdateProductAsync(product);
                return Ok(updatedProduct);
            }
            catch (KeyNotFoundException)
            {
                return NotFound($"Product with ID {id} not found.");
            }
            catch (Exception ex)
            {
                // คุณอาจเพิ่มการ log ได้ที่นี่
                return StatusCode(500, "An error occurred while updating the product.");
            }
        }

        // Delete Product
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            try
            {
                var existingProduct = await _productService.FindProductByIdAsync(id);
                if (existingProduct == null)
                {
                    return NotFound($"Product with ID {id} not found.");
                }

                var productImages = await _productService.GetProductImagesByProductIdAsync(id);
                foreach (var productImage in productImages)
                {
                    _fileService.DeleteFile(productImage.ImageName);
                }

                await _productService.DeleteProductAsync(existingProduct);

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return StatusCode(500, ex.Message);
            }
        }


        // Delete All Products
        [HttpDelete]
        public async Task<IActionResult> DeleteAllProducts()
        {
            try
            {
                var products = await _productService.GetAllProductsAsync();
                if (products == null || !products.Any())
                {
                    return NotFound("No products found to delete.");
                }
                List<string> imageDeletionErrors = new List<string>();
                foreach (var product in products)
                {
                    if (product.ProductImages != null && product.ProductImages.Any())
                    {
                        foreach (var productImage in product.ProductImages)
                        {
                            try
                            {
                                _fileService.DeleteFile(productImage.ImageName);
                            }
                            catch (Exception ex)
                            {
                                imageDeletionErrors.Add($"Unable to delete file {productImage.ImageName}: {ex.Message}");
                            }
                        }
                    }
                }

                var success = await _productService.DeleteAllProductsAsync();
                if (!success)
                {
                    return StatusCode(500, "Unable to delete product data from the database.");
                }

                if (imageDeletionErrors.Any())
                {
                    return StatusCode(500, $"Unable to delete some images: {string.Join(", ", imageDeletionErrors)}");
                }

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deleting all products.");
                return StatusCode(500, "An error occurred while deleting all products.");
            }
        }

        // Search Products by Name
        [HttpGet("search")]
        public async Task<ActionResult<PaginatedResponse<Product>>> SearchProductsByName(string name, int pageNumber = 1, int pageSize = 10)
        {
            try
            {
                var paginatedResponse = await _productService.SearchProductsByNameAsync(name, pageNumber, pageSize);
                return Ok(paginatedResponse);
            }
            catch (Exception)
            {
                return StatusCode(500, "An error occurred while searching products.");
            }
        }

        [HttpGet("search-by-price")]
        public async Task<IActionResult> SearchProductsByPriceRange([FromQuery] decimal minPrice,[FromQuery] decimal maxPrice,[FromQuery] int pageNumber = 1,[FromQuery] int pageSize = 10,[FromQuery] string sortOrder = "none", [FromQuery] string category = "all")
        {
            if (minPrice > maxPrice)
            {
                return BadRequest("Minimum price cannot be greater than maximum price.");
            }

            var result = await _productService.SearchProductsByPriceRangeAsync(minPrice, maxPrice, pageNumber, pageSize, sortOrder, category);

            if (result == null || !result.Items.Any())
            {
                return NotFound("No products found for the specified price range.");
            }

            return Ok(result);
        }

        [HttpPost("import-csv")]
        public async Task<IActionResult> ImportCsv(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest("No file uploaded.");
            }

            return await _productService.ImportCsvWithId(file);

        }

    }
}
