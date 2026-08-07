using Microsoft.AspNetCore.Mvc;
using ShopMall.Models;

namespace ShopMall.Interfaces
{
    public interface IUserService
    {
        Task<IEnumerable<User>> GetUsers();
        Task<User?> GetUser(Guid id);
        Task<User> CreateUser(User user);
        Task<bool> UpdateUser(Guid id, User user);
        Task<bool> DeleteUser(Guid id);
        Task<User?> Login(string username, string password);
    }
}