using Microsoft.Data.SqlClient;
using System.Data;
using ShopMall.Interfaces;
using ShopMall.Models;
using Dapper;

namespace ShopMall.Services
{
    public class UserService : IUserService
    {
        private readonly string _dbKey;

        public UserService(IConfiguration configuration)
        {
            _dbKey = configuration.GetConnectionString("DefaultConnection");
        }

        // ดึงข้อมูลผู้ใช้ทั้งหมด
        public async Task<IEnumerable<User>> GetUsers()
        {
            using (IDbConnection dbConnection = new SqlConnection(_dbKey))
            {
                dbConnection.Open();
                var query = "SELECT * FROM Users";
                return await dbConnection.QueryAsync<User>(query);
            }
        }

        // ดึงข้อมูลผู้ใช้ตาม id
        public async Task<User?> GetUser(Guid id)
        {
            using (IDbConnection dbConnection = new SqlConnection(_dbKey))
            {
                dbConnection.Open();
                var query = "SELECT * FROM Users WHERE UserId = @UserId";
                return await dbConnection.QueryFirstOrDefaultAsync<User>(query, new { UserId = id });
            }
        }

        // สร้างผู้ใช้ใหม่
        public async Task<User> CreateUser(User user)
        {
            using (IDbConnection dbConnection = new SqlConnection(_dbKey))
            {
                dbConnection.Open();

                if (string.IsNullOrWhiteSpace(user.Role))
                {
                    user.Role = "customer";
                }

                var query = @"
                    INSERT INTO Users (UserId, Username, Password, Email, Role, CreatedAt, UserFname, UserLname, Age)
                    VALUES (@UserId, @Username, @Password, @Email, @Role, @CreatedAt, @UserFname, @UserLname, @Age)";

                user.UserId = Guid.NewGuid();
                user.CreatedAt = DateTime.UtcNow;

                await dbConnection.ExecuteAsync(query, user);
                return user;
            }
        }

        // อัปเดตข้อมูลผู้ใช้
        public async Task<bool> UpdateUser(Guid id, User user)
        {
            using (IDbConnection dbConnection = new SqlConnection(_dbKey))
            {
                dbConnection.Open();
                var query = @"
                    UPDATE Users
                    SET Username = @Username, Email = @Email, Role = @Role, UpdatedAt = @UpdatedAt, UserFname = @UserFname, UserLname = @UserLname, Age = @Age
                    WHERE UserId = @UserId";

                user.UpdatedAt = DateTime.UtcNow;
                var rowsAffected = await dbConnection.ExecuteAsync(query, new { user.Username, user.Email, user.Role, user.UpdatedAt, UserId = id, user.UserFname, user.UserLname, user.Age });

                return rowsAffected > 0;
            }
        }

        // ลบผู้ใช้
        public async Task<bool> DeleteUser(Guid id)
        {
            using (IDbConnection dbConnection = new SqlConnection(_dbKey))
            {
                dbConnection.Open();
                var query = "DELETE FROM Users WHERE UserId = @UserId";
                var rowsAffected = await dbConnection.ExecuteAsync(query, new { UserId = id });

                return rowsAffected > 0;
            }
        }

        // ล็อกอิน
        public async Task<User?> Login(string username, string password)
        {
            using (IDbConnection dbConnection = new SqlConnection(_dbKey))
            {
                dbConnection.Open();
                var query = "SELECT * FROM Users WHERE Username = @Username AND Password = @Password";
                return await dbConnection.QueryFirstOrDefaultAsync<User>(query, new { Username = username, Password = password });
            }
        }

    }
}
