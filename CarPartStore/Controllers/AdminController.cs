
﻿using CarPartsStore.Filters;
using CarPartsStore.Models;
using CarPartsStore.Services;
using CarPartStore.Models;
using Microsoft.AspNetCore.Mvc;
using OfficeOpenXml;
using Microsoft.AspNetCore.Http;
using System.IO;
using CarPartsStore.Data;
using Microsoft.EntityFrameworkCore;
using ExcelDataReader;
using System.Text;
using ExcelDataReader.Exceptions;
using CarPartStore.Services;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CarPartsStore.Controllers
{
    [AdminOnly] // حماية جميع الـ Actions
    public class AdminController : Controller
    {
        private readonly IProductService _productService;
        private readonly IExcelService _excelService;
        private readonly IConfiguration _configuration;
        private readonly ApplicationDbContext _context;
        private readonly ISettingsService _settingsService;

        public AdminController(IProductService productService, IExcelService excelService, IConfiguration configuration, ApplicationDbContext context, ISettingsService settingsService)
        {
            _productService = productService;
            _excelService = excelService;
            _configuration = configuration;
            _context = context;
            _settingsService = settingsService; // 👈

        }

        // GET: /Admin/Login
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            if (IsAdminLoggedIn())
                return RedirectToAction("Dashboard");

            return View(); // يستخدم Layout الخاص به
        }

        // POST: /Admin/Login
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string username, string password)
        {
            var isValid = await _settingsService.ValidateLoginAsync(username, password);

            if (isValid)
            {
                HttpContext.Session.SetString("IsAdmin", "true");
                HttpContext.Session.SetString("AdminUser", username);

                TempData["Success"] = "تم تسجيل الدخول بنجاح";
                return RedirectToAction("Dashboard");
            }

            ViewBag.Error = "بيانات الدخول غير صحيحة";
            return View();
        }


        // GET: /Admin/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            var products = await _productService.GetAllProductsAsync();
            var categories = await _productService.GetAllCategoriesAsync();
            var companies = await _productService.GetAllCompaniesAsync();
            var carModels = await _productService.GetAllCarModelsAsync();

            ViewBag.TotalProducts = products.Count();
            ViewBag.TotalCategories = categories.Count();
            ViewBag.TotalCompanies = companies.Count();
            ViewBag.TotalCarModels = carModels.Count();
            ViewBag.RecentProducts = products.Take(5).ToList();
            ViewBag.RecentOrders = new List<object>(); // يمكن إضافته في المستقبل

            return View(products);
        }

        // GET: /Admin/Products
        public async Task<IActionResult> Products(string search = "", int? category = null, int? company = null, int? carModel = null, string sort = "newest")
        {
            IEnumerable<Product> products;

            // فلترة حسب البحث
            if (!string.IsNullOrEmpty(search))
            {
                products = await _productService.SearchProductsAsync(search);
            }
            // فلترة حسب التصنيف
            else if (category.HasValue)
            {
                products = await _productService.GetProductsByCategoryAsync(category.Value);
            }
            else
            {
                products = await _productService.GetAllProductsAsync();
            }

            // فلترة إضافية حسب الشركة والموديل
            if (company.HasValue)
            {
                products = products.Where(p => p.CarModel != null && p.CarModel.CompanyId == company.Value);
            }

            if (carModel.HasValue)
            {
                products = products.Where(p => p.CarModelId == carModel.Value);
            }

            // ترتيب المنتجات
            switch (sort)
            {
                case "oldest":
                    products = products.OrderBy(p => p.CreatedDate);
                    break;
                case "name_asc":
                    products = products.OrderBy(p => p.NameAr);
                    break;
                case "name_desc":
                    products = products.OrderByDescending(p => p.NameAr);
                    break;
                default: // newest
                    products = products.OrderByDescending(p => p.CreatedDate);
                    break;
            }

            var categories = await _productService.GetAllCategoriesAsync();
            var companies = await _productService.GetAllCompaniesAsync();
            var carModels = await _productService.GetAllCarModelsAsync();

            ViewBag.Categories = categories;
            ViewBag.Companies = companies;
            ViewBag.CarModels = carModels;
            ViewBag.SearchTerm = search;
            ViewBag.SelectedCategory = category;
            ViewBag.SelectedCompany = company;
            ViewBag.SelectedCarModel = carModel;
            ViewBag.SortBy = sort;

            return View(products);
        }

        // GET: /Admin/AddProduct
        [HttpGet]
        public async Task<IActionResult> AddProduct()
        {
            var categories = await _productService.GetAllCategoriesAsync();
            var companies = await _productService.GetAllCompaniesAsync();
            var carModels = await _productService.GetAllCarModelsAsync();

            ViewBag.Categories = categories;
            ViewBag.Companies = companies;
            ViewBag.CarModels = carModels;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddProduct(Product product, IFormFile? imageFile)
        {
            Console.WriteLine($"AddProduct POST - بداية: PartNumber={product?.PartNumber}, CarModelId={product?.CarModelId}");

            // ⭐⭐ حل المشكلة: تحويل CarModelId من 0 إلى null
            if (product != null)
            {
                Console.WriteLine($"قبل التعديل: CarModelId = {product.CarModelId}");
                product.CarModelId = product.CarModelId == 0 ? null : product.CarModelId;
                Console.WriteLine($"بعد التعديل: CarModelId = {product.CarModelId}");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    Console.WriteLine($"ModelState صالح - حفظ الصورة إذا وجدت");

                    // حفظ الصورة إذا تم رفعها
                    if (imageFile != null && imageFile.Length > 0)
                    {
                        var fileName = await SaveImageAsync(imageFile);
                        if (!string.IsNullOrEmpty(fileName))
                        {
                            product.ImageUrl = $"/images/products/{fileName}";
                            Console.WriteLine($"تم حفظ الصورة: {product.ImageUrl}");
                        }
                    }
                    else
                    {
                        Console.WriteLine("لا توجد صورة مرفوعة");
                    }

                    product.CreatedDate = DateTime.Now;
                    Console.WriteLine($"جاري استدعاء AddProductAsync...");

                    await _productService.AddProductAsync(product);

                    TempData["Success"] = "تمت إضافة المنتج بنجاح";
                    Console.WriteLine("تمت إضافة المنتج بنجاح، إعادة التوجيه إلى Products");

                    return RedirectToAction("Products");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"حدث خطأ في AddProduct: {ex.Message}");
                    Console.WriteLine($"StackTrace: {ex.StackTrace}");
                    ModelState.AddModelError("", $"حدث خطأ: {ex.Message}");
                }
            }
            else
            {
                // ⭐⭐ طباعة أخطاء ModelState للتشخيص
                Console.WriteLine("ModelState غير صالح، الأخطاء:");
                foreach (var key in ModelState.Keys)
                {
                    var errors = ModelState[key].Errors;
                    if (errors.Any())
                    {
                        Console.WriteLine($"  {key}:");
                        foreach (var error in errors)
                        {
                            Console.WriteLine($"    - {error.ErrorMessage}");
                        }
                    }
                }
            }

            // إعادة تحميل البيانات
            var categories = await _productService.GetAllCategoriesAsync();
            var companies = await _productService.GetAllCompaniesAsync();
            var carModels = await _productService.GetAllCarModelsAsync();

            ViewBag.Categories = categories;
            ViewBag.Companies = companies;
            ViewBag.CarModels = carModels;

            Console.WriteLine("إعادة تحميل نموذج AddProduct مع الأخطاء");
            return View(product);
        }
        // GET: /Admin/EditProduct/{id}
        [HttpGet]
        public async Task<IActionResult> EditProduct(int id)
        {
            try
            {
                var product = await _productService.GetProductByIdAsync(id);
                if (product == null)
                {
                    TempData["Error"] = "المنتج غير موجود";
                    return RedirectToAction("Products");
                }

                var categories = await _productService.GetAllCategoriesAsync();
                var companies = await _productService.GetAllCompaniesAsync();
                var carModels = await _productService.GetAllCarModelsAsync();

                ViewBag.Categories = categories;
                ViewBag.Companies = companies;
                ViewBag.CarModels = carModels;

                return View(product);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"حدث خطأ: {ex.Message}";
                return RedirectToAction("Products");
            }
        }
        // POST: /Admin/UpdateProduct
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProduct(Product product, IFormFile? imageFile)
        {
            Console.WriteLine($"UpdateProduct - ProductId: {product?.Id}, CarModelId قبل: {product?.CarModelId}");

            // ⭐ حل المشكلة: تحويل CarModelId من 0 إلى null
            if (product != null)
            {
                product.CarModelId = product.CarModelId == 0 ? null : product.CarModelId;
                Console.WriteLine($"CarModelId بعد التعديل: {product.CarModelId}");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // 1. استرجاع المنتج الحالي
                    var existingProduct = await _productService.GetProductByIdAsync(product.Id);
                    if (existingProduct == null)
                    {
                        TempData["Error"] = "المنتج غير موجود";
                        return RedirectToAction("Products");
                    }

                    // 2. تحديث الخصائص
                    existingProduct.PartNumber = product.PartNumber;
                    existingProduct.NameAr = product.NameAr;
                    existingProduct.NameEn = product.NameEn;
                    existingProduct.DescriptionAr = product.DescriptionAr;
                    existingProduct.DescriptionEn = product.DescriptionEn;
                    existingProduct.CategoryId = product.CategoryId;
                    existingProduct.CarModelId = product.CarModelId; // ⭐ هذا مهم
                    existingProduct.UpdatedDate = DateTime.Now;

                    // 3. تحديث الصورة إذا تم رفع صورة جديدة
                    if (imageFile != null && imageFile.Length > 0)
                    {
                        var fileName = await SaveImageAsync(imageFile);
                        if (!string.IsNullOrEmpty(fileName))
                        {
                            // حذف الصورة القديمة إذا كانت موجودة
                            if (!string.IsNullOrEmpty(existingProduct.ImageUrl))
                            {
                                DeleteImage(existingProduct.ImageUrl);
                            }
                            existingProduct.ImageUrl = $"/images/products/{fileName}";
                        }
                    }

                    // 4. حفظ التعديلات
                    await _productService.UpdateProductAsync(existingProduct);

                    TempData["Success"] = "تم تحديث المنتج بنجاح";
                    return RedirectToAction("Products");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"خطأ في UpdateProduct: {ex.Message}");
                    Console.WriteLine($"StackTrace: {ex.StackTrace}");
                    ModelState.AddModelError("", $"حدث خطأ: {ex.Message}");
                }
            }
            else
            {
                Console.WriteLine("ModelState غير صالح:");
                foreach (var key in ModelState.Keys)
                {
                    var errors = ModelState[key].Errors;
                    if (errors.Any())
                    {
                        Console.WriteLine($"  {key}:");
                        foreach (var error in errors)
                        {
                            Console.WriteLine($"    - {error.ErrorMessage}");
                        }
                    }
                }
            }

            // إعادة تحميل البيانات للعرض
            var categories = await _productService.GetAllCategoriesAsync();
            var companies = await _productService.GetAllCompaniesAsync();
            var carModels = await _productService.GetAllCarModelsAsync();

            ViewBag.Categories = categories;
            ViewBag.Companies = companies;
            ViewBag.CarModels = carModels;

            return View("EditProduct", product);
        }

        // POST: /Admin/DeleteProduct/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            try
            {
                Console.WriteLine($"DeleteProduct POST - بدء حذف المنتج {id}");

                var product = await _productService.GetProductByIdAsync(id);
                if (product == null)
                {
                    Console.WriteLine($"المنتج {id} غير موجود");
                    return Json(new { success = false, message = "المنتج غير موجود" });
                }

                Console.WriteLine($"المنتج الذي سيتم حذفه: {product.NameAr} (رقم القطعة: {product.PartNumber})");

                // حذف الصورة إذا كانت موجودة
                if (!string.IsNullOrEmpty(product.ImageUrl))
                {
                    Console.WriteLine($"حذف الصورة: {product.ImageUrl}");
                    DeleteImage(product.ImageUrl);
                }

                // حذف المنتج من قاعدة البيانات
                await _productService.DeleteProductAsync(id);

                Console.WriteLine($"تم حذف المنتج {id} بنجاح");

                return Json(new
                {
                    success = true,
                    message = "تم حذف المنتج بنجاح",
                    productId = id
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"خطأ في DeleteProduct: {ex.Message}");
                Console.WriteLine($"StackTrace: {ex.StackTrace}");

                return Json(new
                {
                    success = false,
                    message = $"حدث خطأ أثناء الحذف: {ex.Message}"
                });
            }
        }

        // GET: /Admin/ImportExcel
        [HttpGet]
        public IActionResult ImportExcel()
        {
            return View();
        }

        // POST: /Admin/ImportExcel
        [HttpPost]
        [ValidateAntiForgeryToken]
        [HttpPost]
        public async Task<IActionResult> ImportExcel(IFormFile file)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

            if (file == null || file.Length == 0)
            {
                ModelState.AddModelError("file", "يرجى اختيار ملف.");
                return View();
            }

            var allowedExtensions = new[] { ".xlsx", ".xls" };
            var extension = Path.GetExtension(file.FileName).ToLower();
            if (!allowedExtensions.Contains(extension))
            {
                ModelState.AddModelError("file", "الصيغة المسموحة: .xlsx أو .xls فقط.");
                return View();
            }

            try
            {
                int addedCount = 0;
                int skippedCount = 0;
                var errors = new List<string>();
                var productsToAdd = new List<Product>();

                // جلب البيانات مسبقاً لتحسين الأداء
                var existingPartNumbers = await _context.Products
                    .Select(p => p.PartNumber)
                    .ToListAsync();

                var categories = await _context.Categories
                    .Select(c => new { c.Id, c.NameAr, c.NameEn })
                    .ToListAsync();

                var carModels = await _context.CarModels
                    .Select(m => new { m.Id, m.NameAr, m.NameEn })
                    .ToListAsync();

                using (var stream = file.OpenReadStream())
                using (var reader = ExcelReaderFactory.CreateReader(stream))
                {
                    bool isFirstRow = true;
                    int rowNumber = 0;

                    while (reader.Read())
                    {
                        rowNumber++;

                        if (isFirstRow)
                        {
                            isFirstRow = false;
                            continue;
                        }

                        try
                        {
                            string partNumber = reader.GetValue(0)?.ToString()?.Trim() ?? "";
                            string categoryName = reader.GetValue(5)?.ToString()?.Trim() ?? "";
                            string carModelName = reader.GetValue(6)?.ToString()?.Trim() ?? "";

                            // 1. تجاهل الصف إذا كان PartNumber فارغاً
                            if (string.IsNullOrWhiteSpace(partNumber))
                            {
                                break;
                            }

                            // 2. التحقق من تكرار PartNumber
                            if (existingPartNumbers.Contains(partNumber))
                            {
                                errors.Add($"الصف {rowNumber}: تم تخطي المنتج '{partNumber}' لأنه موجود مسبقاً");
                                skippedCount++;
                                continue;
                            }

                            // 3. البحث عن Category ID بناءً على الاسم
                            if (string.IsNullOrWhiteSpace(categoryName))
                            {
                                errors.Add($"الصف {rowNumber}: اسم التصنيف فارغ - تم تخطي الصف");
                                skippedCount++;
                                continue;
                            }

                            var category = categories.FirstOrDefault(c =>
                                c.NameAr.Equals(categoryName, StringComparison.OrdinalIgnoreCase) ||
                                c.NameEn.Equals(categoryName, StringComparison.OrdinalIgnoreCase));

                            if (category == null)
                            {
                                errors.Add($"الصف {rowNumber}: التصنيف '{categoryName}' غير موجود في قاعدة البيانات - تم تخطي الصف");
                                skippedCount++;
                                continue;
                            }

                            // 4. البحث عن CarModel ID بناءً على الاسم (اسم الموديل)
                            int? carModelId = null;
                            if (!string.IsNullOrWhiteSpace(carModelName))
                            {
                                var carModel = carModels.FirstOrDefault(m =>
                                    m.NameAr.Equals(carModelName, StringComparison.OrdinalIgnoreCase) ||
                                    m.NameEn.Equals(carModelName, StringComparison.OrdinalIgnoreCase));

                                if (carModel != null)
                                {
                                    carModelId = carModel.Id;
                                }
                                else
                                {
                                    // تحذير فقط، لا نتجاهل الصف
                                    errors.Add($"الصف {rowNumber}: تحذير - الموديل '{carModelName}' غير موجود، سيتم إضافة المنتج بدون موديل");
                                }
                            }

                            // 5. إنشاء المنتج الجديد
                            var product = new Product
                            {
                                PartNumber = partNumber,
                                NameAr = reader.GetValue(1)?.ToString()?.Trim() ?? "",
                                NameEn = reader.GetValue(2)?.ToString()?.Trim() ?? "",
                                DescriptionAr = reader.GetValue(3)?.ToString()?.Trim() ?? "",
                                DescriptionEn = reader.GetValue(4)?.ToString()?.Trim() ?? "",
                                CategoryId = category.Id,
                                CarModelId = carModelId,
                                CreatedDate = DateTime.Now,
                            };

                            productsToAdd.Add(product);
                            existingPartNumbers.Add(partNumber); // لمنع التكرار داخل الملف نفسه
                            addedCount++;
                        }
                        catch (Exception ex)
                        {
                            errors.Add($"الصف {rowNumber}: خطأ غير متوقع - {ex.Message}");
                            skippedCount++;
                        }
                    }
                }

                // حفظ جميع المنتجات مرة واحدة
                if (productsToAdd.Any())
                {
                    await _context.Products.AddRangeAsync(productsToAdd);
                    await _context.SaveChangesAsync();
                }

                // إعداد رسائل النتائج
                if (errors.Any())
                {
                    TempData["ImportErrors"] = string.Join("<br/>", errors.Take(50));
                }

                TempData["Success"] = $"✅ تم إضافة {addedCount} منتج جديد بنجاح";

                if (skippedCount > 0)
                {
                    TempData["Warning"] = $"⚠ تم تخطي {skippedCount} صف (تكرار أو أخطاء)";
                }

                return RedirectToAction("Products");
            }
            catch (HeaderException)
            {
                ModelState.AddModelError("file", "الملف غير صالح أو تالف. يرجى اختيار ملف Excel صحيح.");
                return View();
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("file", $"حدث خطأ غير متوقع: {ex.Message}");
                return View();
            }
        }

        // GET: /Admin/ExportProducts
        public async Task<IActionResult> ExportProducts()
        {
            try
            {
                var products = await _productService.GetAllProductsAsync();
                var excelData = await _excelService.ExportProductsToExcelAsync(products.ToList());

                return File(excelData,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"Products_Export_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"حدث خطأ أثناء التصدير: {ex.Message}";
                return RedirectToAction("Products");
            }
        }

        // GET: /Admin/ExportTemplate
        public IActionResult ExportTemplate()
        {
            try
            {
                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("نموذج الاستيراد");
                    worksheet.RightToLeft = true; // تنسيق اللغة العربية

                    // ترويسات الأعمدة
                    worksheet.Cell(1, 1).Value = "رقم المنتج";
                    worksheet.Cell(1, 2).Value = "الاسم بالعربي";
                    worksheet.Cell(1, 3).Value = "الاسم بالإنجليزي";
                    worksheet.Cell(1, 4).Value = "الوصف بالعربي";
                    worksheet.Cell(1, 5).Value = "الوصف بالإنجليزي";
                    worksheet.Cell(1, 6).Value = "التصنيف";
                    worksheet.Cell(1, 7).Value = "الموديل";

                    // تنسيق الترويسات
                    for (int i = 1; i <= 7; i++)
                    {
                        worksheet.Cell(1, i).Style.Font.Bold = true;
                        worksheet.Cell(1, i).Style.Fill.BackgroundColor = XLColor.LightBlue;
                        worksheet.Cell(1, i).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    }

                    // مثال للبيانات - الصف 2
                    worksheet.Cell(2, 1).Value = "AF-TOY-001";
                    worksheet.Cell(2, 2).Value = "فلتر هواء تويوتا";
                    worksheet.Cell(2, 3).Value = "Toyota Air Filter";
                    worksheet.Cell(2, 4).Value = "فلتر هواء عالي الجودة";
                    worksheet.Cell(2, 5).Value = "High quality air filter";
                    worksheet.Cell(2, 6).Value = "محرك";
                    worksheet.Cell(2, 7).Value = "كامري";

                    // مثال آخر - الصف 3
                    worksheet.Cell(3, 1).Value = "SP-NIS-001";
                    worksheet.Cell(3, 2).Value = "شمعات إشعال نيسان";
                    worksheet.Cell(3, 3).Value = "Nissan Spark Plugs";
                    worksheet.Cell(3, 4).Value = "شمعات إشعال أصلية";
                    worksheet.Cell(3, 5).Value = "Original spark plugs";
                    worksheet.Cell(3, 6).Value = "محرك";
                    worksheet.Cell(3, 7).Value = "ألنترا";


                    // تلوين الصفوف بالتناوب
                    for (int row = 2; row <= 4; row++)
                    {
                        if (row % 2 == 0)
                        {
                            var rowRange = worksheet.Range(row, 1, row, 7);
                            rowRange.Style.Fill.BackgroundColor = XLColor.WhiteSmoke;
                        }
                    }

                    // ضبط عرض الأعمدة
                    worksheet.Columns().AdjustToContents();

                    // تحديد عرض ثابت للأعمدة المهمة
                    worksheet.Column(1).Width = Math.Max(worksheet.Column(1).Width, 15); // رقم المنتج
                    worksheet.Column(2).Width = Math.Max(worksheet.Column(2).Width, 25); // الاسم عربي
                    worksheet.Column(3).Width = Math.Max(worksheet.Column(3).Width, 25); // الاسم إنجليزي
                    worksheet.Column(6).Width = Math.Max(worksheet.Column(6).Width, 15); // التصنيف
                    worksheet.Column(7).Width = Math.Max(worksheet.Column(7).Width, 15); // الموديل





                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        var excelData = stream.ToArray();

                        return File(excelData,
                            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                            "نموذج_استيراد_المنتجات.xlsx");
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"حدث خطأ أثناء إنشاء القالب: {ex.Message}";
                return RedirectToAction("ImportExcel");
            }
        }
        // GET: /Admin/Logout
        public IActionResult Logout()
        {
            HttpContext.Session.Remove("IsAdmin");
            HttpContext.Session.Remove("AdminUser");
            TempData["Success"] = "تم تسجيل الخروج بنجاح";
            return RedirectToAction("Login");
        }

        // GET: /Admin/Settings
        [AdminOnly]
        public IActionResult Settings()
        {
            ViewBag.AdminUsername = _configuration["AdminCredentials:Username"];
            ViewBag.WhatsAppNumber = _configuration["WhatsAppNumber"];
            ViewBag.StoreEmail = _configuration["StoreSettings:Email"] ?? "info@carpartsstore.com";
            ViewBag.StoreAddress = _configuration["StoreSettings:Address"] ?? "الرياض، السعودية";

            return View();
        }

        // POST: /Admin/UpdateSettings
        [HttpPost]
        [AdminOnly]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateSettings(string newPassword, string confirmPassword)
        {
            if (!string.IsNullOrEmpty(newPassword))
            {
                if (newPassword != confirmPassword)
                {
                    TempData["Error"] = "كلمة المرور غير متطابقة";
                    return RedirectToAction("Settings");
                }

                // هنا يمكنك تحديث كلمة المرور في قاعدة البيانات
                TempData["Success"] = "تم تحديث كلمة المرور بنجاح";
            }

            return RedirectToAction("Settings");
        }

        // POST: /Admin/UpdateStoreSettings
        [HttpPost]
        [AdminOnly]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateStoreSettings(string whatsappNumber, string email, string address)
        {
            // هنا يمكنك حفظ الإعدادات في قاعدة البيانات
            TempData["Success"] = "تم تحديث إعدادات المتجر بنجاح";
            return RedirectToAction("Settings");
        }

        // API: الحصول على التصنيفات الفرعية (لـ AJAX)
        [HttpGet]
        public async Task<JsonResult> GetSubCategories(int parentId)
        {
            var subCategories = await _productService.GetSubCategoriesAsync(parentId);
            return Json(subCategories);
        }

        // API: التحقق من رقم القطعة (للتأكد من عدم التكرار)
        [HttpGet]
        public async Task<JsonResult> CheckPartNumber(string partNumber, int? productId = null)
        {
            var products = await _productService.SearchProductsAsync(partNumber);
            var existingProduct = products.FirstOrDefault(p => p.PartNumber == partNumber && p.Id != productId);

            return Json(new { exists = existingProduct != null });
        }

        // API: الحصول على موديلات سيارة حسب الشركة
        [HttpGet]
        public async Task<JsonResult> GetCarModelsByCompany(int companyId)
        {
            var carModels = await _productService.GetCarModelsByCompanyAsync(companyId);
            var result = carModels.Select(cm => new {
                id = cm.Id,
                nameAr = cm.NameAr,
                nameEn = cm.NameEn,
                companyName = cm.Company?.NameAr
            }).ToList();
            return Json(result);
        }

        // API: الحصول على إحصائيات النظام
        [HttpGet]
        public async Task<JsonResult> GetStatistics()
        {
            var products = await _productService.GetAllProductsAsync();
            var categories = await _productService.GetAllCategoriesAsync();
            var companies = await _productService.GetAllCompaniesAsync();
            var carModels = await _productService.GetAllCarModelsAsync();

            return Json(new
            {
                totalProducts = products.Count(),
                totalCategories = categories.Count(),
                totalCompanies = companies.Count(),
                totalCarModels = carModels.Count(),
                recentProducts = products.OrderByDescending(p => p.CreatedDate).Take(5).Select(p => new {
                    id = p.Id,
                    nameAr = p.NameAr,
                    partNumber = p.PartNumber,
                    createdDate = p.CreatedDate.ToString("yyyy/MM/dd")
                })
            });
        }

        // ===== دوال مساعدة =====

        private async Task<string> SaveImageAsync(IFormFile imageFile)
        {
            if (imageFile == null || imageFile.Length == 0)
                return null;

            // التحقق من نوع الملف
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
            var extension = Path.GetExtension(imageFile.FileName).ToLower();

            if (!allowedExtensions.Contains(extension))
                throw new Exception("نوع الملف غير مسموح به");

            // التحقق من حجم الملف
            if (imageFile.Length > 5 * 1024 * 1024)
                throw new Exception("حجم الملف كبير جداً");

            // إنشاء اسم فريد للملف
            var fileName = Guid.NewGuid().ToString() + extension;
            var uploadsFolder = Path.Combine("wwwroot", "images", "products");

            // إنشاء المجلد إذا لم يكن موجوداً
            if (!Directory.Exists(uploadsFolder))
                Directory.CreateDirectory(uploadsFolder);

            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await imageFile.CopyToAsync(stream);
            }

            return fileName;
        }

        private void DeleteImage(string imageUrl)
        {
            if (string.IsNullOrEmpty(imageUrl))
                return;

            var imagePath = Path.Combine("wwwroot", imageUrl.TrimStart('/'));
            if (System.IO.File.Exists(imagePath))
            {
                System.IO.File.Delete(imagePath);
            }
        }

        // التحقق من تسجيل دخول الأدمن
        private bool IsAdminLoggedIn()
        {
            return HttpContext.Session.GetString("IsAdmin") == "true";
        }
        // GET: /Admin/Categories
        public async Task<IActionResult> Categories()
        {
            try
            {
                var categories = await _context.Categories
                    .Include(c => c.Products)
                    .OrderBy(c => c.NameAr)
                    .ToListAsync();

                // إحصائيات
                ViewBag.TotalCategories = categories.Count;
                ViewBag.CategoriesWithProducts = categories.Count(c => c.Products.Any());

                return View(categories);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"خطأ في تحميل الفئات: {ex.Message}";
                return View(new List<Category>());
            }
        }

        // GET: /Admin/AddCategory
        public IActionResult AddCategory()
        {
            return View();
        }

        // POST: /Admin/AddCategory
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCategory(Category category)
        {
            try
            {
                // تنظيف البيانات
                category.NameAr = category.NameAr?.Trim();
                category.NameEn = category.NameEn?.Trim();

                // إزالة الحقول غير المستخدمة
                category.Description = null;
                category.ParentId = null;

                // التحقق من البيانات المطلوبة
                if (string.IsNullOrWhiteSpace(category.NameAr))
                {
                    ModelState.AddModelError("NameAr", "اسم الفئة بالعربي مطلوب");
                }

                if (string.IsNullOrWhiteSpace(category.NameEn))
                {
                    ModelState.AddModelError("NameEn", "اسم الفئة بالإنجليزي مطلوب");
                }

                // التحقق من عدم تكرار الاسم العربي
                var existingNameAr = await _context.Categories
                    .AnyAsync(c => c.NameAr.ToLower() == category.NameAr.ToLower());

                if (existingNameAr)
                {
                    ModelState.AddModelError("NameAr", "اسم الفئة بالعربي موجود مسبقاً");
                }

                // التحقق من عدم تكرار الاسم الإنجليزي
                var existingNameEn = await _context.Categories
                    .AnyAsync(c => c.NameEn.ToLower() == category.NameEn.ToLower());

                if (existingNameEn)
                {
                    ModelState.AddModelError("NameEn", "اسم الفئة بالإنجليزي موجود مسبقاً");
                }

                if (!ModelState.IsValid)
                {
                    // إضافة الفئة
                    _context.Categories.Add(category);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = $"تم إضافة الفئة '{category.NameAr}' بنجاح";
                    return RedirectToAction(nameof(Categories));
                }

                return View(category);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"حدث خطأ أثناء إضافة الفئة: {ex.Message}";
                return View(category);
            }
        }

        // GET: /Admin/EditCategory/{id}
        public async Task<IActionResult> EditCategory(int id)
        {
            try
            {
                var category = await _context.Categories.FindAsync(id);

                if (category == null)
                {
                    TempData["ErrorMessage"] = "الفئة غير موجودة";
                    return RedirectToAction(nameof(Categories));
                }

                return View(category);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"خطأ في تحميل صفحة التعديل: {ex.Message}";
                return RedirectToAction(nameof(Categories));
            }
        }

        // POST: /Admin/EditCategory/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCategory(int id, Category category)
        {
            if (id != category.Id)
            {
                TempData["ErrorMessage"] = "معرف الفئة غير متطابق";
                return RedirectToAction(nameof(Categories));
            }

            try
            {
                // تنظيف البيانات
                category.NameAr = category.NameAr?.Trim();
                category.NameEn = category.NameEn?.Trim();

                // إزالة الحقول غير المستخدمة
                category.Description = null;
                category.ParentId = null;

                // التحقق من البيانات المطلوبة
                if (string.IsNullOrWhiteSpace(category.NameAr))
                {
                    ModelState.AddModelError("NameAr", "اسم الفئة بالعربي مطلوب");
                }

                if (string.IsNullOrWhiteSpace(category.NameEn))
                {
                    ModelState.AddModelError("NameEn", "اسم الفئة بالإنجليزي مطلوب");
                }

                // التحقق من عدم تكرار الاسم العربي (استثناء الفئة الحالية)
                var existingNameAr = await _context.Categories
                    .AnyAsync(c => c.NameAr.ToLower() == category.NameAr.ToLower() && c.Id != id);

                if (existingNameAr)
                {
                    ModelState.AddModelError("NameAr", "اسم الفئة بالعربي موجود مسبقاً في فئة أخرى");
                }

                // التحقق من عدم تكرار الاسم الإنجليزي (استثناء الفئة الحالية)
                var existingNameEn = await _context.Categories
                    .AnyAsync(c => c.NameEn.ToLower() == category.NameEn.ToLower() && c.Id != id);

                if (existingNameEn)
                {
                    ModelState.AddModelError("NameEn", "اسم الفئة بالإنجليزي موجود مسبقاً في فئة أخرى");
                }

                if (!ModelState.IsValid)
                {
                    try
                    {
                        // تحديث الحقول المطلوبة فقط
                        var existingCategory = await _context.Categories.FindAsync(id);
                        if (existingCategory == null)
                        {
                            TempData["ErrorMessage"] = "الفئة لم تعد موجودة";
                            return RedirectToAction(nameof(Categories));
                        }

                        existingCategory.NameAr = category.NameAr;
                        existingCategory.NameEn = category.NameEn;

                        _context.Update(existingCategory);
                        await _context.SaveChangesAsync();

                        TempData["SuccessMessage"] = $"تم تحديث الفئة '{category.NameAr}' بنجاح";
                        return RedirectToAction(nameof(Categories));
                    }
                    catch (DbUpdateConcurrencyException)
                    {
                        if (!CategoryExists(category.Id))
                        {
                            TempData["ErrorMessage"] = "الفئة لم تعد موجودة";
                            return RedirectToAction(nameof(Categories));
                        }
                        else
                        {
                            throw;
                        }
                    }
                }

                return View(category);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"حدث خطأ أثناء تعديل الفئة: {ex.Message}";
                return View(category);
            }
        }

        // الخيار البديل: استخدام POST بدلاً من DELETE
        // POST: /Admin/DeleteCategory
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            try
            {
                Console.WriteLine($"DeleteCategory POST - بدء حذف الفئة {id}");

                // البحث عن الفئة مع المنتجات المرتبطة
                var category = await _context.Categories
                    .Include(c => c.Products)
                    .FirstOrDefaultAsync(c => c.Id == id);

                if (category == null)
                {
                    Console.WriteLine($"الفئة {id} غير موجودة");
                    return Json(new { success = false, message = "الفئة غير موجودة" });
                }

                Console.WriteLine($"الفئة التي سيتم حذفها: {category.NameAr} (الاسم الإنجليزي: {category.NameEn})");

                // التحقق من وجود منتجات مرتبطة
                if (category.Products != null && category.Products.Any())
                {
                    var productCount = category.Products.Count;
                    Console.WriteLine($"الفئة تحتوي على {productCount} منتج");
                    return Json(new
                    {
                        success = false,
                        message = $"لا يمكن حذف الفئة لأنها تحتوي على {productCount} منتج"
                    });
                }

                // الحذف من قاعدة البيانات
                _context.Categories.Remove(category);
                await _context.SaveChangesAsync();

                Console.WriteLine($"تم حذف الفئة {id} بنجاح");

                return Json(new
                {
                    success = true,
                    message = "تم حذف الفئة بنجاح",
                    categoryId = id
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"خطأ في DeleteCategory: {ex.Message}");
                Console.WriteLine($"StackTrace: {ex.StackTrace}");

                return Json(new
                {
                    success = false,
                    message = $"حدث خطأ أثناء الحذف: {ex.Message}"
                });
            }
        }

        // ============== HELPER METHODS ============== //

        private bool CategoryExists(int id)
        {
            return _context.Categories.Any(e => e.Id == id);
        }

        // GET: /Admin/Offers
        // ==============================
        [Route("Admin/Offers")]


        public async Task<IActionResult> Offers(string status = "all", string search = "")
        {
            IQueryable<Offers> query = _context.Offers
                .Include(o => o.Product)
                .OrderByDescending(o => o.AddedAt);

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(o =>
                    o.Product != null &&
                    (o.Product.NameAr.Contains(search) ||
                     o.Product.NameEn.Contains(search) ||
                     o.Product.PartNumber.Contains(search)));
            }

            switch (status)
            {
                case "active":
                    query = query.Where(o => o.ExpireAt > DateTime.Now);
                    break;
                case "expired":
                    query = query.Where(o => o.ExpireAt <= DateTime.Now);
                    break;
            }

            return View(await query.ToListAsync());
        }

        // ==============================
        // GET: /Admin/CreateOffer
        // ==============================
        [Route("Admin/CreateOffer")]

        public async Task<IActionResult> CreateOffer()
        {
            await LoadOfferViewData();

            return View(new Offers
            {
                AddedAt = DateTime.Now,
                ExpireAt = DateTime.Now.AddDays(7),
                DiscountPercent = 10
            });
        }

        // ==============================
        // POST: /Admin/CreateOffer
        // ==============================
        [Route("Admin/CreateOffer")]

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateOffer(Offers offer)
        {
            offer.AddedAt = DateTime.Now;

            if (offer.ExpireAt <= offer.AddedAt)
                ModelState.AddModelError("ExpireAt", "تاريخ الانتهاء يجب أن يكون بعد تاريخ الإضافة");

            if (offer.DiscountPercent <= 0 || offer.DiscountPercent > 100)
                ModelState.AddModelError("DiscountPercent", "نسبة الخصم يجب أن تكون بين 1 و 100");

            var productExists = await _context.Products.AnyAsync(p => p.Id == offer.ProductId);
            if (!productExists)
                ModelState.AddModelError("ProductId", "المنتج غير موجود");

            var hasActiveOffer = await _context.Offers.AnyAsync(o =>
                o.ProductId == offer.ProductId && o.ExpireAt > DateTime.Now);

            if (hasActiveOffer)
                ModelState.AddModelError("ProductId", "المنتج لديه عرض نشط بالفعل");

            if (!ModelState.IsValid)
            {
                await LoadOfferViewData();
                _context.Offers.Add(offer);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "تم إنشاء العرض بنجاح";
                return RedirectToAction(nameof(Offers));
            }

            return RedirectToAction(nameof(Offers));

        }

        // ==============================
        // GET: /Admin/EditOffer/5
        // ==============================
        [Route("Admin/EditOffer")]

        public async Task<IActionResult> EditOffer(int id)
        {
            var offer = await _context.Offers.FindAsync(id);
            if (offer == null) return RedirectToAction(nameof(Offers));

            await LoadOfferViewData(offer.ProductId);
            return View(offer);
        }

        // ==============================
        // POST: /Admin/EditOffer/5
        // ==============================
        [Route("Admin/EditOffer")]

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditOffer(int id, Offers offer)
        {
            if (id != offer.Id) return BadRequest();

            var original = await _context.Offers.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id);
            if (original == null) return RedirectToAction(nameof(Offers));

            offer.AddedAt = original.AddedAt;

            if (offer.ExpireAt <= offer.AddedAt)
                ModelState.AddModelError("ExpireAt", "تاريخ الانتهاء يجب أن يكون بعد تاريخ الإضافة");

            var hasAnotherActive = await _context.Offers.AnyAsync(o =>
                o.ProductId == offer.ProductId &&
                o.Id != id &&
                o.ExpireAt > DateTime.Now);

            if (hasAnotherActive)
                ModelState.AddModelError("ProductId", "يوجد عرض نشط آخر لهذا المنتج");

            if (!ModelState.IsValid)
            {
                await LoadOfferViewData(offer.ProductId);
                _context.Update(offer);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "تم تعديل العرض بنجاح";
                return RedirectToAction(nameof(Offers));
            }

            _context.Update(offer);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "تم تعديل العرض بنجاح";
            return RedirectToAction(nameof(Offers));
        }

        // ==============================
        // POST: /Admin/DeleteOffer
        // ==============================
        [Route("Admin/DeleteOffer")]

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteOffer(int id)
        {
            var offer = await _context.Offers.FindAsync(id);
            if (offer == null)
                return Json(new { success = false, message = "العرض غير موجود" });

            _context.Offers.Remove(offer);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "تم حذف العرض بنجاح" });
        }

        // ==============================
        // Helpers
        // ==============================
        private async Task LoadOfferViewData(int? selectedProductId = null)
        {
            var products = await _context.Products
                .OrderBy(p => p.NameAr)
                .Select(p => new
                {
                    p.Id,
                    Name = $"{p.NameAr} ({p.PartNumber})"
                })
                .ToListAsync();

            ViewBag.Products = new SelectList(products, "Id", "Name", selectedProductId);
        }


    }

    // سماح الوصول بدون تسجيل دخول للـ Actions المحددة
    [AttributeUsage(AttributeTargets.Method)]
    public class AllowAnonymousAttribute : Attribute
    {
    }
}
