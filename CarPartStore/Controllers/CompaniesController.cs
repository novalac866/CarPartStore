
using CarPartsStore.Filters;
using CarPartsStore.Models;
using CarPartsStore.Services;
using CarPartStore.Models;
using Microsoft.AspNetCore.Mvc;

namespace CarPartsStore.Controllers
{
    [AdminOnly]
    public class CompaniesController : Controller
    {
        private readonly IProductService _productService;

        public CompaniesController(IProductService productService)
        {
            _productService = productService;
        }

        // GET: /Admin/Companies
        public async Task<IActionResult> Index()
        {
            var companies = await _productService.GetAllCompaniesAsync();
            return View(companies);
        }

        // GET: /Admin/Companies/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: /Admin/Companies/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Company company)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var addedCompany = await _productService.AddCompanyAsync(company);
                    TempData["Success"] = "تمت إضافة الشركة بنجاح";
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }
            return View(company);
        }

        // GET: /Admin/Companies/Edit/{id}
        public async Task<IActionResult> Edit(int id)
        {
            var company = await _productService.GetCompanyByIdAsync(id);
            if (company == null)
            {
                TempData["Error"] = "الشركة غير موجودة";
                return RedirectToAction("Index");
            }
            return View(company);
        }

        // POST: /Admin/Companies/Edit/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Company company)
        {
            if (id != company.Id)
            {
                TempData["Error"] = "الشركة غير موجودة";
                return RedirectToAction("Index");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    await _productService.UpdateCompanyAsync(company);
                    TempData["Success"] = "تم تحديث الشركة بنجاح";
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }
            return View(company);
        }

        // POST: /Admin/Companies/Delete/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> Delete(int id)
        {
            try
            {
                var result = await _productService.DeleteCompanyAsync(id);
                if (result)
                {
                    return Json(new { success = true, message = "تم حذف الشركة بنجاح" });
                }
                else
                {
                    return Json(new { success = false, message = "الشركة غير موجودة" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // AJAX: البحث في الشركات
        [HttpGet]
        public async Task<JsonResult> Search(string term)
        {
            var companies = await _productService.GetAllCompaniesAsync();
            var filteredCompanies = companies
                .Where(c => c.NameAr.Contains(term) || c.NameEn.Contains(term))
                .Select(c => new { id = c.Id, name = $"{c.NameAr} ({c.NameEn})" })
                .ToList();
            return Json(filteredCompanies);
        }
    }
}
