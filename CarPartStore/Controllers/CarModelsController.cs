using CarPartsStore.Filters;
using CarPartsStore.Services;
using CarPartStore.Models;
using Microsoft.AspNetCore.Mvc;

namespace CarPartsStore.Controllers
{
    [AdminOnly]
    public class CarModelsController : Controller
    {
        private readonly IProductService _productService;

        public CarModelsController(IProductService productService)
        {
            _productService = productService;
        }

        // GET: /Admin/CarModels
        // GET: /Admin/CarModels
        public async Task<IActionResult> Index()
        {
            try
            {
                // **تأكد من تحميل بيانات الشركة مع الموديلات**
                var carModels = await _productService.GetAllCarModelsAsync();

                // **سجل للتصحيح**
                Console.WriteLine($"عدد الموديلات المسترجعة: {carModels?.Count}");
                if (carModels != null)
                {
                    foreach (var model in carModels)
                    {
                        Console.WriteLine($"موديل: {model.NameAr}, CompanyId: {model.CompanyId}, Company: {model.Company?.NameAr ?? "NULL"}");
                    }
                }

                var companies = await _productService.GetAllCompaniesAsync();
                Console.WriteLine($"عدد الشركات: {companies?.Count}");

                ViewBag.Companies = companies ?? new List<Company>();

                return View(carModels ?? new List<CarModel>());
            }
            catch (Exception ex)
            {
                // **سجل الخطأ الكامل**
                Console.WriteLine($"خطأ في Index: {ex.Message}");
                Console.WriteLine($"StackTrace: {ex.StackTrace}");

                TempData["Error"] = $"حدث خطأ في تحميل البيانات: {ex.Message}";
                ViewBag.Companies = new List<Company>();
                return View(new List<CarModel>());
            }
        }

        // GET: /Admin/CarModels/Create
        public async Task<IActionResult> Create()
        {
            try
            {
                var companies = await _productService.GetAllCompaniesAsync();

                // تحقق من وجود شركات
                if (companies == null || !companies.Any())
                {
                    TempData["Warning"] = "لا توجد شركات متاحة. الرجاء إضافة شركة أولاً.";
                    ViewBag.Companies = new List<Company>();
                }
                else
                {
                    ViewBag.Companies = companies;
                }

                return View();
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"حدث خطأ: {ex.Message}";
                return RedirectToAction("Index");
            }
        }

        // POST: /Admin/CarModels/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CarModel carModel)
        {
            // إزالة خطأ Company من ModelState
            ModelState.Remove("Company");

            if (ModelState.IsValid)
            {
                try
                {
                    if (carModel.CompanyId <= 0)
                    {
                        ModelState.AddModelError("CompanyId", "الرجاء اختيار الشركة المصنعة");
                        throw new Exception("الرجاء اختيار الشركة المصنعة");
                    }

                    var addedCarModel = await _productService.AddCarModelAsync(carModel);
                    TempData["Success"] = "تمت إضافة الموديل بنجاح";
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"حدث خطأ: {ex.Message}");
                }
            }

            var companies = await _productService.GetAllCompaniesAsync();
            ViewBag.Companies = companies ?? new List<Company>();
            return View(carModel);
        }

        // GET: /Admin/CarModels/Edit/{id}
        // GET: /Admin/CarModels/Edit/{id}
        // GET: /Admin/CarModels/Edit/{id}
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                // استخدام الطريقة الجديدة
                var carModel = await _productService.GetCarModelForEditAsync(id);
                if (carModel == null)
                {
                    TempData["Error"] = "الموديل غير موجود";
                    return RedirectToAction("Index");
                }

                var companies = await _productService.GetAllCompaniesAsync();
                ViewBag.Companies = companies;

                return View(carModel);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"حدث خطأ: {ex.Message}";
                return RedirectToAction("Index");
            }
        }
        // POST: /Admin/CarModels/Edit/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, CarModel carModel)
        {
            Console.WriteLine($"=== بدء التعديل ===");
            Console.WriteLine($"ID: {carModel.Id}");
            Console.WriteLine($"NameAr: {carModel.NameAr}");
            Console.WriteLine($"NameEn: {carModel.NameEn}");
            Console.WriteLine($"CompanyId: {carModel.CompanyId}");

            if (id != carModel.Id)
            {
                TempData["Error"] = "الموديل غير موجود";
                return RedirectToAction("Index");
            }

            try
            {
                // ⭐⭐ الحل: إزالة Company من ModelState ⭐⭐
                ModelState.Remove("Company");

                // تحقق يدوي من البيانات الأساسية
                if (string.IsNullOrWhiteSpace(carModel.NameAr))
                    ModelState.AddModelError("NameAr", "اسم الموديل بالعربي مطلوب");

                if (string.IsNullOrWhiteSpace(carModel.NameEn))
                    ModelState.AddModelError("NameEn", "اسم الموديل بالإنجليزي مطلوب");

                if (carModel.CompanyId <= 0)
                    ModelState.AddModelError("CompanyId", "الرجاء اختيار الشركة المصنعة");

                if (ModelState.IsValid)
                {
                    // إنشاء كائن جديد مع البيانات الأساسية فقط
                    var modelToUpdate = new CarModel
                    {
                        Id = carModel.Id,
                        NameAr = carModel.NameAr.Trim(),
                        NameEn = carModel.NameEn.Trim(),
                        CompanyId = carModel.CompanyId
                        // لا تضف Company هنا!
                    };

                    await _productService.UpdateCarModelAsync(modelToUpdate);
                    TempData["Success"] = "تم تحديث الموديل بنجاح";
                    return RedirectToAction("Index");
                }
                else
                {
                    // تسجيل أخطاء التحقق
                    var errors = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToList();

                    Console.WriteLine($"أخطاء التحقق: {string.Join(", ", errors)}");
                    TempData["Error"] = $"خطأ في البيانات: {string.Join(", ", errors)}";
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"خطأ في التعديل: {ex.Message}");
                Console.WriteLine($"StackTrace: {ex.StackTrace}");

                ModelState.AddModelError("", $"حدث خطأ: {ex.Message}");
                TempData["Error"] = $"خطأ: {ex.Message}";
            }

            // إعادة تحميل الشركات لعرضها
            var companies = await _productService.GetAllCompaniesAsync();
            ViewBag.Companies = companies ?? new List<Company>();

            return View(carModel);
        }

        // POST: /Admin/CarModels/Delete/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> Delete(int id)
        {
            try
            {
                var result = await _productService.DeleteCarModelAsync(id);
                if (result)
                {
                    return Json(new { success = true, message = "تم حذف الموديل بنجاح" });
                }
                else
                {
                    return Json(new { success = false, message = "الموديل غير موجود" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // AJAX: الحصول على موديلات الشركة
        [HttpGet]
        public async Task<JsonResult> GetByCompany(int companyId)
        {
            try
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
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}
