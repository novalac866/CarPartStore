// في Services/AuthService.cs
using System.Security.Cryptography;
using System.Text;

namespace CarPartsStore.Services
{
    public interface IAuthService
    {
        bool ValidateAdmin(string username, string password);
        string HashPassword(string password);
    }

    public class AuthService : IAuthService
    {
        private readonly IConfiguration _configuration;

        public AuthService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public bool ValidateAdmin(string username, string password)
        {
            var adminUser = _configuration["AdminCredentials:Username"];
            var hashedAdminPass = _configuration["AdminCredentials:HashedPassword"];

            return username == adminUser && HashPassword(password) == hashedAdminPass;
        }

        public string HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                var bytes = Encoding.UTF8.GetBytes(password);
                var hash = sha256.ComputeHash(bytes);
                return Convert.ToBase64String(hash);
            }
        }
    }
}