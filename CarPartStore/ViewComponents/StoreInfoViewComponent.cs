using CarPartStore.Services;
using Microsoft.AspNetCore.Mvc;

namespace CarPartStore.ViewComponents
{
    public class StoreInfoViewComponent : ViewComponent
    {
        private readonly ISettingsService _settingsService;

        public StoreInfoViewComponent(ISettingsService settingsService)
        {
            _settingsService = settingsService;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var settings = await _settingsService.GetSettingsAsync();
            return View(settings);
        }
    }
}
