using CarPartsStore.Models;
using CarPartsStore.Services;
using CarPartStore.Models;
using Microsoft.AspNetCore.Mvc;

namespace CarPartsStore.Controllers
{
    public class ProductController : Controller
    {
        private readonly IProductService _productService;

        public ProductController(IProductService productService)
        {
            _productService = productService;
        }

        public async Task<IActionResult> Index(int? categoryId, string search)
        {
            IEnumerable<Product> products;

            if (!string.IsNullOrEmpty(search))
            {
                products = await _productService.SearchProductsAsync(search);
                ViewBag.SearchTerm = search;
            }
            else if (categoryId.HasValue)
            {
                products = await _productService.GetProductsByCategoryAsync(categoryId.Value);
                ViewBag.CategoryId = categoryId;
            }
            else
            {
                products = await _productService.GetAllProductsAsync();
            }

            var categories = await _productService.GetAllCategoriesAsync();
            ViewBag.Categories = categories;

            return View(products);
        }

        // داخل ProductController.cs - تحديث دالة SearchProducts
        [HttpGet] // تغيير من HttpPost إلى HttpGet لتلقي طلبات AJAX
        public async Task<JsonResult> SearchProducts(string term, bool autoComplete = false)
        {
            if (string.IsNullOrWhiteSpace(term))
                return Json(new List<object>());

            var products = await _productService.SearchProductsAsync(term);

            if (autoComplete)
            {
                // إرجاع بيانات مختصرة للبحث التلقائي
                var result = products.Select(p => new
                {
                    id = p.Id,
                    nameAr = p.NameAr,
                    nameEn = p.NameEn,
                    partNumber = p.PartNumber,
                    imageUrl = p.ImageUrl,
                    categoryNameAr = p.Category?.NameAr ?? "",
                    categoryNameEn = p.Category?.NameEn ?? ""
                }).Take(10).ToList(); // تحديد 10 نتائج فقط للبحث التلقائي

                return Json(result);
            }
            else
            {
                // البحث العادي
                var result = products.Select(p => new
                {
                    id = p.Id,
                    nameAr = p.NameAr,
                    nameEn = p.NameEn,
                    partNumber = p.PartNumber,
                    category = p.Category?.NameAr ?? ""
                });

                return Json(result);
            }
        }
    }
}