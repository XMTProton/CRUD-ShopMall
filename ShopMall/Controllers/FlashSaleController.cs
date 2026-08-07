using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ShopMall.Interfaces;
using ShopMall.Models;

namespace ShopMall.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class FlashSaleController : ControllerBase
    {
        private readonly IFlashSaleService _flashSaleService;

        public FlashSaleController(IFlashSaleService flashSaleService) 
        {
            _flashSaleService = flashSaleService;
        }


        // Get all Flash Sale products
        [HttpGet("all")]
        public async Task<IActionResult> GetFlashSellProducts()
        {
            try
            {
                var products = await _flashSaleService.FlashSale();
                return Ok(products);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("paginated")]
        public async Task<IActionResult> GetPaginatedFlashSales([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10)
        {
            if (pageNumber < 1 || pageSize < 1)
                return BadRequest("Page number and page size must be greater than zero.");

            var result = await _flashSaleService.GetPaginatedFlashSalesAsync(pageNumber, pageSize);
            return Ok(result);
        }

        [HttpGet]
        public async Task<IActionResult> GetPaginatedActiveFlashSales(int pageNumber = 1, int pageSize = 10)
        {
            var paginatedFlashSales = await _flashSaleService.GetPaginatedActiveFlashSalesAsync(pageNumber, pageSize);
            return Ok(paginatedFlashSales);
        }


        // Get paginated Flash Sale products
        [HttpGet("search")]
        public async Task<ActionResult<PaginatedResponse<FlashSale>>> SearchFlashSales(
        [FromQuery] string name = "", // กำหนดค่าเริ่มต้นเป็นค่าว่าง
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 5)
        {
            // เรียกใช้ service เพื่อค้นหา Flash Sale
            var result = await _flashSaleService.SearchFlashSalesAsync(name, pageNumber, pageSize);

            // ตรวจสอบว่า result หรือ Items เป็น null หรือไม่
            if (result == null || result.Items == null || !result.Items.Any()) // ใช้ .Any() แทนการใช้ .Count
            {
                // ส่งสถานะ 204 No Content ถ้าไม่มีข้อมูล
                return NoContent();
            }

            // คืนค่า result เมื่อมีข้อมูล
            return Ok(result);
        }

        //Get Flash Sale Id
        [HttpGet("{id}")]
        public async Task<IActionResult> GetFlashSaleById(int id)
        {
            var flashSale = await _flashSaleService.GetFlashSaleByIdAsync(id);
            if (flashSale == null)
            {
                return NotFound($"Flash sale with ID {id} not found.");
            }

            return Ok(flashSale);
        }


        [HttpPost]
        public async Task<IActionResult> CreateFlashSale([FromBody] FlashSale flashSale)
        {
            if (flashSale == null)
                return BadRequest("FlashSale object is null.");

            try
            {
                var createdFlashSale = await _flashSaleService.CreateFlashSaleAsync(flashSale);
                return CreatedAtAction(nameof(GetFlashSellProducts), new { id = createdFlashSale.FlashSaleId }, createdFlashSale);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }


        // Update FlashSale
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateFlashSale(int id, [FromBody] FlashSale flashSale)
        {
            if (flashSale == null || id != flashSale.FlashSaleId)
                return BadRequest("Invalid flash sale data.");

            try
            {
                var updatedFlashSale = await _flashSaleService.UpdateFlashSaleAsync(id, flashSale);
                if (updatedFlashSale == null)
                    return NotFound($"FlashSale with ID {id} not found.");

                return Ok(updatedFlashSale);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }


        // Delete FlashSale
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteFlashSale(int id)
        {
            try
            {
                var success = await _flashSaleService.DeleteFlashSaleAsync(id);
                if (!success)
                    return NotFound($"FlashSale with ID {id} not found.");

                return NoContent(); // 204
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }


    }
}
