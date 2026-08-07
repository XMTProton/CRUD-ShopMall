using ShopMall.Models;
using ShopMall.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;

namespace ShopMall.Controllers
{   
    [Route("api/[controller]")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly IConfiguration _configuration;

        public UsersController(IUserService userService, IConfiguration configuration)
        {
            _userService = userService;
            _configuration = configuration;
        }

        // ดึงข้อมูลผู้ใช้ทั้งหมด
        [HttpGet]
        public async Task<ActionResult<IEnumerable<User>>> GetUsers()
        {
            var users = await _userService.GetUsers();
            return Ok(users);
        }

        // ดึงข้อมูลผู้ใช้ตาม id
        [HttpGet("{id}")]
        public async Task<ActionResult<User>> GetUser(Guid id)
        {
            var user = await _userService.GetUser(id);
            if (user == null)
                return NotFound();
            return Ok(user);
        }

        // สร้างผู้ใช้ใหม่
        [HttpPost]
        public async Task<ActionResult<User>> CreateUser([FromBody] User user)
        {
            if (user == null)
                return BadRequest("User data is required.");

            var createdUser = await _userService.CreateUser(user);
            return CreatedAtAction(nameof(GetUser), new { id = createdUser.UserId }, createdUser);
        }

        // อัปเดตข้อมูลผู้ใช้
        [HttpPut("{id}")]
        public async Task<ActionResult> UpdateUser(Guid id, [FromBody] User user)
        {
            if (id != user.UserId)
                return BadRequest("User ID mismatch.");

            var result = await _userService.UpdateUser(id, user);
            if (!result)
                return NotFound();

            return NoContent();
        }

        // ลบผู้ใช้
        [Authorize(Roles = "admin")]
        [HttpDelete("{id}")]
        public async Task<ActionResult> DeleteUser(Guid id)
        {
            var result = await _userService.DeleteUser(id);
            if (!result)
                return NotFound();

            return NoContent();
        }

        [HttpPost("login")]
        public async Task<ActionResult<object>> Login([FromBody] LoginRequest request)
        {
            if (request == null)
                return BadRequest("Login credentials are required.");

            var user = await _userService.Login(request.Username, request.Password);
            if (user == null)
                return Unauthorized();

            var claims = new[]
            {
                new Claim("UserId", user.UserId.ToString()),
                new Claim("Username", user.Username),
                new Claim("Role", user.Role ?? "customer"),
                new Claim("UserFname", user.UserFname),
                new Claim("UserLname", user.UserLname)
            };

            var secretKey = _configuration["Jwt:ShopMall:SecretKey"];
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey ?? "ShopMallSecretKey_2025_04_30@Demo"));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                claims: claims,
                expires: DateTime.UtcNow.AddHours(2),
                signingCredentials: creds
            );

            return Ok(new
            {
                token = new JwtSecurityTokenHandler().WriteToken(token),
                user = new
                {
                    user.UserId,
                    user.Username,
                    user.Email,
                    user.Role,
                    user.UserFname,
                    user.UserLname
                }
            });
        }

        [Authorize]
        [HttpGet("profile")]
        public IActionResult GetProfile()
        {
            var username = User.FindFirst("Username")?.Value;
            return Ok($"Hello {username}, this is your profile!");
        }
    }

}
