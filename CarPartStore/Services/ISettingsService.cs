using CarPartStore.Models;

namespace CarPartStore.Services
{
    public interface ISettingsService
    {
        Task<bool> ValidateLoginAsync(string username, string password); // ✅ أضف هذا السطر
        Task<Settings> GetSettingsAsync();
        Task UpdateAccountAsync(string newPassword);
        Task UpdateStoreAsync(string whatsapp, string email, string address);
    }
}
