using CarPartsStore.Data;
using CarPartStore.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CarPartStore.Services
{
    public class SettingsService : ISettingsService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPasswordHasher<Settings> _passwordHasher;

        public SettingsService(
            ApplicationDbContext context,
            IPasswordHasher<Settings> passwordHasher) // ⬅️ أضف هذا
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        public async Task<Settings> GetSettingsAsync()
        {
            var settings = await _context.Settings.FirstOrDefaultAsync();

            if (settings == null)
            {
                // إعدادات افتراضية في حال عدم وجود إعدادات
                settings = await CreateDefaultSettingsAsync();
            }

            return settings;
        }

        private async Task<Settings> CreateDefaultSettingsAsync()
        {
            var settings = new Settings
            {
                AdminUsername = "admin",
                WhatsAppNumber = "777777777",
                StoreEmail = "admin@store.com",
                StoreAddress = "عنوان المتجر"
            };

            // تشفير كلمة المرور الافتراضية باستخدام PasswordHasher
            settings.PasswordHash = _passwordHasher.HashPassword(settings, "admin123");

            _context.Settings.Add(settings);
            await _context.SaveChangesAsync();

            return settings;
        }

        public async Task<bool> ValidateLoginAsync(string username, string password)
        {
            try
            {
                var settings = await GetSettingsAsync();

                if (settings.AdminUsername != username)
                {
                    Console.WriteLine($"❌ اسم المستخدم غير صحيح: {username} (المتوقع: {settings.AdminUsername})");
                    return false;
                }

                // استخدام PasswordHasher للتحقق من كلمة المرور
                var result = _passwordHasher.VerifyHashedPassword(
                    settings,
                    settings.PasswordHash,
                    password
                );

                bool isValid = result == PasswordVerificationResult.Success;

                Console.WriteLine($"🔐 نتيجة التحقق: {result} | صالح: {isValid}");
                Console.WriteLine($"🔐 التشفير المستخدم في قاعدة البيانات: {settings.PasswordHash.Substring(0, 50)}...");

                return isValid;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ خطأ في ValidateLoginAsync: {ex.Message}");
                Console.WriteLine($"🔍 StackTrace: {ex.StackTrace}");
                return false;
            }
        }

        public async Task UpdateAccountAsync(string newPassword)
        {
            if (string.IsNullOrWhiteSpace(newPassword)) return;

            var settings = await GetSettingsAsync();

            // استخدام PasswordHasher لتشفير كلمة المرور الجديدة
            settings.PasswordHash = _passwordHasher.HashPassword(settings, newPassword);

            await _context.SaveChangesAsync();
        }

        public async Task UpdateStoreAsync(string whatsapp, string email, string address)
        {
            var settings = await GetSettingsAsync();
            settings.WhatsAppNumber = whatsapp;
            settings.StoreEmail = email;
            settings.StoreAddress = address;
            await _context.SaveChangesAsync();
        }
    }
}