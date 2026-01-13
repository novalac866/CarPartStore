using CarPartsStore.Filters;
using CarPartStore.Services;
using Microsoft.AspNetCore.Mvc;

namespace CarPartStore.Controllers
{
    [AdminOnly]
    public class SettingsController : Controller
    {
        private readonly ISettingsService _settingsService;

        public SettingsController(ISettingsService settingsService)
        {
            _settingsService = settingsService;
        }

        public async Task<IActionResult> Index()
        {
            var settings = await _settingsService.GetSettingsAsync();
            ViewBag.AdminUsername = settings.AdminUsername;
            ViewBag.WhatsAppNumber = settings.WhatsAppNumber;
            ViewBag.StoreEmail = settings.StoreEmail;
            ViewBag.StoreAddress = settings.StoreAddress;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateSettings(string newPassword, string confirmPassword)
        {
            if (newPassword != confirmPassword)
            {
                TempData["Error"] = "كلمات المرور غير متطابقة";
                return RedirectToAction("Index");
            }

            await _settingsService.UpdateAccountAsync(newPassword);
            TempData["Success"] = "تم تحديث إعدادات الحساب بنجاح";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStoreSettings(string whatsappNumber, string email, string address)
        {
            await _settingsService.UpdateStoreAsync(whatsappNumber, email, address);
            TempData["Success"] = "تم تحديث إعدادات المتجر بنجاح";
            return RedirectToAction("Index");
        }
    }
}
