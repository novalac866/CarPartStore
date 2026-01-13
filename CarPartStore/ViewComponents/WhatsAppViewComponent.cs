using CarPartStore.Services;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace CarPartStore.ViewComponents
{
    public class WhatsAppViewComponent : ViewComponent
    {
        private readonly ISettingsService _settingsService;

        public WhatsAppViewComponent(ISettingsService settingsService)
        {
            _settingsService = settingsService;
        }

        // يُستدعى تلقائيًا عند استخدام Component.InvokeAsync
        public async Task<IViewComponentResult> InvokeAsync()
        {
            // جلب إعدادات المتجر من الداتابيس
            var settings = await _settingsService.GetSettingsAsync();

            // تمريرها للـ View الخاص بالـ Component
            return View(settings);
        }
    }
}
