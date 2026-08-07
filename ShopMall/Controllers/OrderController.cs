using Microsoft.AspNetCore.Mvc;
using ShopMall.Interfaces;
using ShopMall.Models;

namespace ShopMall.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderService _orderService;

        public OrdersController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var orders = await _orderService.GetAllOrders();
            return Ok(orders);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var order = await _orderService.GetOrderById(id);
            if (order == null) return NotFound();
            return Ok(order);
        }

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetOrdersByUserId(Guid userId)
        {
            var orders = await _orderService.GetOrdersByUserId(userId);
            return Ok(orders);
        }
     
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] Order order)
        {
            if (order == null)
                return BadRequest("ข้อมูลคำสั่งซื้อไม่ถูกต้อง");

            var orderId = await _orderService.CreateOrderAsync(order);  // รับค่า OrderId จาก Service
            if (orderId > 0)
            {
                order.OrderId = orderId;  // ตั้งค่า OrderId ที่ได้จากการสร้างคำสั่งซื้อ
                return CreatedAtAction(nameof(GetById), new { id = orderId }, order);  // ส่งกลับข้อมูลคำสั่งซื้อที่สร้างใหม่
            }
            else
            {
                return StatusCode(500, "เกิดข้อผิดพลาดในการสร้างคำสั่งซื้อ");
            }
        }
    }
}

