using CarPartsStore.Models;
using CarPartsStore.Services;
using CarPartsStore.Data; // أضف هذا
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore; // أضف هذا
using System.Diagnostics;
using System.Globalization; // أضف هذا
using System.Text; // أضف هذا

namespace CarPartsStore.Controllers
{
    public class HomeController : Controller
    {
        private readonly IProductService _productService;
        private readonly ApplicationDbContext _context; // أضف هذا
        private readonly ILogger<HomeController> _logger;
        private readonly IConfiguration _configuration;

        // عدل الـ Constructor ليأخذ ApplicationDbContext
        public HomeController(IProductService productService,
                            ApplicationDbContext context, // أضف هذا
                            ILogger<HomeController> logger,
                            IConfiguration configuration)
        {
            _productService = productService;
            _context = context; // أضف هذا
            _logger = logger;
            _configuration = configuration;
        }

        // استبدل دالة Index الحالية بهذه الدالة الجديدة
        public async Task<IActionResult> Index(int? companyId = null, int? carModelId = null, int? categoryId = null)
        {
            // جلب كل المنتجات مع علاقاتها
            var query = _context.Products
                .Include(p => p.Category)
                .Include(p => p.CarModel)
                .ThenInclude(cm => cm.Company)
                .AsQueryable();

            // تحقق مما إذا كانت الشركة موجودة
            if (companyId.HasValue && companyId > 0)
            {
                var companyExists = await _context.Companies.AnyAsync(c => c.Id == companyId);
                if (companyExists)
                {
                    query = query.Where(p => p.CarModel != null && p.CarModel.CompanyId == companyId);
                    ViewBag.SelectedCompanyId = companyId;

                    // جلب موديلات هذه الشركة
                    ViewBag.CarModels = await _context.CarModels
                        .Where(cm => cm.CompanyId == companyId)
                        .ToListAsync();

                    // جلب اسم الشركة المحددة
                    var selectedCompany = await _context.Companies.FindAsync(companyId);
                    ViewBag.SelectedCompanyName = selectedCompany != null ?
                        (CultureInfo.CurrentCulture.TextInfo.IsRightToLeft ? selectedCompany.NameAr : selectedCompany.NameEn)
                        : "";
                }
                else
                {
                    ViewBag.SelectedCompanyId = null;
                }
            }

            if (carModelId.HasValue && carModelId > 0)
            {
                query = query.Where(p => p.CarModelId == carModelId);
                ViewBag.SelectedCarModelId = carModelId;
            }

            if (categoryId.HasValue && categoryId > 0)
            {
                query = query.Where(p => p.CategoryId == categoryId);
                ViewBag.SelectedCategoryId = categoryId;
            }
            else
            {
                ViewBag.SelectedCategoryId = 0;
            }

            // جلب البيانات
            var products = await query.ToListAsync();

            // جلب التصنيفات باستخدام ProductService
            var categories = await _productService.GetAllCategoriesAsync();

            // جلب كل الشركات
            var companies = await _context.Companies.ToListAsync();

            // **جلب إعدادات المتجر - الرمز المضاف**
            var settings = await _context.Settings.FirstOrDefaultAsync();
            ViewBag.Settings = settings;

            // تحديث ViewBag
            ViewBag.Categories = categories;
            ViewBag.Companies = companies;
            ViewBag.WhatsAppNumber = _configuration["WhatsAppNumber"];

            // إضافة حالة RTL
            ViewBag.IsRTL = CultureInfo.CurrentCulture.TextInfo.IsRightToLeft;

            return View(products);
        }
        // أضف هذه الدوال لـ AJAX
        [HttpGet]
        public async Task<JsonResult> GetCarModels(int companyId)
        {
            try
            {
                var carModels = await _context.CarModels
                    .Where(cm => cm.CompanyId == companyId)
                    .Select(cm => new
                    {
                        id = cm.Id,
                        nameAr = cm.NameAr,
                        nameEn = cm.NameEn,
                        productCount = _context.Products.Count(p => p.CarModelId == cm.Id)
                    })
                    .Where(cm => cm.productCount > 0)
                    .ToListAsync();

                return Json(new { success = true, carModels });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<JsonResult> GetFilterInfo(int? companyId, int? carModelId, int? categoryId)
        {
            try
            {
                var info = new StringBuilder();
                var isRTL = CultureInfo.CurrentCulture.TextInfo.IsRightToLeft;

                if (companyId.HasValue && companyId > 0)
                {
                    var company = await _context.Companies.FindAsync(companyId);
                    if (company != null)
                    {
                        info.Append(isRTL ? company.NameAr : company.NameEn);
                    }
                }

                if (carModelId.HasValue && carModelId > 0)
                {
                    var carModel = await _context.CarModels
                        .Include(cm => cm.Company)
                        .FirstOrDefaultAsync(cm => cm.Id == carModelId);

                    if (carModel != null)
                    {
                        if (info.Length > 0) info.Append(" - ");
                        info.Append(isRTL ? carModel.NameAr : carModel.NameEn);
                    }
                }

                if (categoryId.HasValue && categoryId > 0)
                {
                    var category = await _context.Categories.FindAsync(categoryId);
                    if (category != null)
                    {
                        if (info.Length > 0) info.Append(" - ");
                        info.Append(isRTL ? category.NameAr : category.NameEn);
                    }
                }

                return Json(new { success = true, info = info.ToString() });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // باقي الدوال تبقى كما هي
        [HttpGet]
        public IActionResult Contact()
        {
            ViewBag.WhatsAppNumber = _configuration["WhatsAppNumber"];
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Contact(ContactModel model)
        {
            if (ModelState.IsValid)
            {
                // هنا يمكنك إرسال البريد الإلكتروني أو حفظ الرسالة
                TempData["SuccessMessage"] = "تم إرسال رسالتك بنجاح، سنتواصل معك قريباً.";
                _logger.LogInformation($"New contact message from {model.Name} ({model.Email}): {model.Subject}");

                return RedirectToAction("Contact");
            }

            ViewBag.WhatsAppNumber = _configuration["WhatsAppNumber"];
            return View(model);
        }

        [Route("/Home/Error")]
        [Route("/Error")]
        public IActionResult Error()
        {
            var errorViewModel = new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            };

            _logger.LogError($"Error occurred. RequestId: {errorViewModel.RequestId}");
            return View(errorViewModel);
        }

        [Route("/Home/NotFound")]
        [Route("/NotFound")]
        public IActionResult NotFoundPage()
        {
            _logger.LogWarning($"Page not found: {HttpContext.Request.Path}");
            return View("NotFound");
        }

        [HttpPost]
        public IActionResult SetLanguage(string culture, string returnUrl)
        {
            Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
                new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1) }
            );

            return LocalRedirect(returnUrl);
        }
    }

    public class ErrorViewModel
    {
        public string RequestId { get; set; }
        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    }
}