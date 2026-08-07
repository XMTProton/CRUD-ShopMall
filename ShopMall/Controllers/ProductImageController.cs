using System.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ShopMall.Interfaces;
using ShopMall.Models;
using ShopMall.Services;

namespace ShopMall.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductImageController : ControllerBase
    {
        private readonly IProductImageService _productImageService;

        public ProductImageController(IProductImageService productImage)
        {
            _productImageService = productImage;
        }

        // ดึงข้อมูลรูปภาพตาม productId
        [HttpGet("{productId}")]
        public async Task<IActionResult> GetImagesByProductId(int productId)
        {
            var images = await _productImageService.GetImagesByProductIdAsync(productId);
            if (images == null || images.Count == 0)
            {
                return NotFound("No images found for this product.");
            }

            return Ok(images);
        }

        [HttpPut("update/{productId}")]
        public async Task<IActionResult> UpdateProductImages(int productId, [FromForm] List<IFormFile> newImages, [FromServices] IFileService fileService)
        {
            string[] allowedFileExtensions = { ".jpg", ".jpeg", ".png" };

            try
            {
                var existingImages = await _productImageService.GetImagesByProductIdAsync(productId);

                foreach (var img in existingImages)
                {
                    fileService.DeleteFile(img.ImageName); // ลบไฟล์ออกจากโฟลเดอร์
                    await _productImageService.DeleteImageByIdAsync(img.Id); // ลบจาก DB
                }

                int order = 1;
                foreach (var imageFile in newImages)
                {
                    var imageName = await fileService.SaveFileAsync(imageFile, allowedFileExtensions);
                    var newImage = new ProductImage
                    {
                        ProductId = productId,
                        ImageName = imageName,
                        ImageType = "Preview",
                        OrderImage = order++
                    };

                    await _productImageService.AddProductImageAsync(newImage);
                }

                return Ok("Images updated.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        // เพิ่มรูปภาพใหม่
        [HttpPost]
        public async Task<IActionResult> AddProductImageAsync([FromBody] ProductImage productImage)
        {
            if (productImage == null)
            {
                return BadRequest("ProductImage data is required.");
            }

            var newImage = await _productImageService.AddProductImageAsync(productImage);

            if (newImage != null)
            {
                return CreatedAtAction(nameof(GetImagesByProductId), new { productId = productImage.ProductId }, newImage);
            }

            return StatusCode(500, "An error occurred while adding the image.");
        }

        // ลบรูปภาพโดยใช้ imageId
        [HttpDelete("{imageId}")]
        public async Task<IActionResult> DeleteProductImageAsync(int imageId)
        {
            try
            {
                await _productImageService.DeleteImageByIdAsync(imageId);
                return NoContent(); // ส่งคืนสถานะ 204 No Content เมื่อการลบสำเร็จ
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred while deleting the image: {ex.Message}");
            }
        }

        // ลบรูปภาพทั้งหมดที่เกี่ยวข้องกับ productId
        [HttpDelete("product/{productId}")]
        public async Task<IActionResult> DeleteImagesByProductIdAsync(int productId)
        {
            try
            {
                await _productImageService.DeleteImagesByProductIdAsync(productId);
                return NoContent(); // ส่งคืนสถานะ 204 No Content เมื่อการลบสำเร็จ
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred while deleting images for the product: {ex.Message}");
            }
        }
    }
}
