using CarPartsStore.Data;
using CarPartsStore.Models;
using CarPartsStore.Services;
using CarPartStore.Services;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace CarPartsStore.Controllers
{
    public class CartController : Controller
    {
        private readonly IProductService _productService;
        private readonly IExcelService _excelService;
        private readonly IWebHostEnvironment _environment;
        private readonly IConfiguration _configuration;
        private readonly bool _isRTL;
        private readonly IEmailService _emailService;
        private readonly ApplicationDbContext _dbContext;

        public CartController(IProductService productService,
            IExcelService excelService,
            IWebHostEnvironment environment,
            IConfiguration configuration,
           IEmailService emailService,
            ApplicationDbContext dbContext)
        {
            _productService = productService;
            _excelService = excelService;
            _environment = environment;
            _configuration = configuration;
            _isRTL = System.Globalization.CultureInfo.CurrentCulture.TextInfo.IsRightToLeft;
            _emailService = emailService;
            _dbContext = dbContext;
        }

        public IActionResult Index()
        {
            var cart = GetCart();
            return View(cart);
        }

        [HttpPost]
        public IActionResult AddToCart(int productId, int quantity = 1)
        {
            if (quantity < 1)
            {
                return Json(new
                {
                    success = false,
                    message = "⚠️ الكمية يجب أن تكون 1 على الأقل"
                });
            }

            var product = _productService.GetProductByIdAsync(productId).Result;

            if (product == null)
            {
                return Json(new
                {
                    success = false,
                    message = "❌ المنتج غير موجود"
                });
            }

            var cart = GetCart();
            var existingItem = cart.FirstOrDefault(item => item.ProductId == productId);

            if (existingItem != null)
            {
                existingItem.Quantity += quantity;
            }
            else
            {
                cart.Add(new CartItem
                {
                    ProductId = product.Id,
                    PartNumber = product.PartNumber,
                    NameAr = product.NameAr,
                    NameEn = product.NameEn,
                    Quantity = quantity,
                    AddedDate = DateTime.Now
                });
            }

            SaveCart(cart);

            var productName = _isRTL ? product.NameAr : product.NameEn;
            return Json(new
            {
                success = true,
                count = cart.Count,
                totalItems = cart.Sum(i => i.Quantity),
                message = $"✅ تم إضافة '{productName}' إلى السلة ({quantity} قطعة)"
            });
        }

        [HttpPost]
        public IActionResult UpdateQuantity(int productId, int quantity)
        {
            if (quantity < 1)
            {
                return Json(new
                {
                    success = false,
                    message = "⚠️ الكمية يجب أن تكون 1 على الأقل"
                });
            }

            if (quantity > 999)
            {
                return Json(new
                {
                    success = false,
                    message = "⚠️ الحد الأقصى للكمية هو 999"
                });
            }

            var cart = GetCart();
            var item = cart.FirstOrDefault(item => item.ProductId == productId);

            if (item != null)
            {
                item.Quantity = quantity;
                SaveCart(cart);

                return Json(new
                {
                    success = true,
                    message = "✅ تم تحديث الكمية بنجاح",
                    totalItems = cart.Sum(i => i.Quantity)
                });
            }

            return Json(new
            {
                success = false,
                message = "❌ المنتج غير موجود في السلة"
            });
        }

        [HttpPost]
        public IActionResult RemoveFromCart(int productId)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(item => item.ProductId == productId);

            if (item != null)
            {
                var productName = _isRTL ? item.NameAr : item.NameEn;
                cart.Remove(item);
                SaveCart(cart);

                TempData["Success"] = $"🗑️ تم حذف المنتج '{productName}' من سلة المشتريات";
                return Json(new
                {
                    success = true,
                    message = "تم الحذف بنجاح"
                });
            }

            return Json(new
            {
                success = false,
                message = "المنتج غير موجود في السلة"
            });
        }

        // تصدير السلة وإرسال البريد
        [HttpPost]
        public async Task<IActionResult> ExportCart(string customerName, string phoneNumber, string email = "", string notes = "", string lang = "ar")
        {
            bool isRTL = lang == "ar";

            if (string.IsNullOrWhiteSpace(customerName))
            {
                TempData["Error"] = isRTL ? "⚠️ الرجاء إدخال اسمك الكامل للمتابعة" : "⚠️ Please enter your full name";
                return RedirectToAction("Index");
            }

            if (string.IsNullOrWhiteSpace(phoneNumber))
            {
                TempData["Error"] = isRTL ? "📱 يرجى إدخال رقم هاتف صحيح للتواصل معك" : "📱 Please enter a valid phone number";
                return RedirectToAction("Index");
            }

            if (!System.Text.RegularExpressions.Regex.IsMatch(phoneNumber, @"^05\d{8}$"))
            {
                TempData["Error"] = isRTL
                    ? "❌ رقم الهاتف غير صحيح. يجب أن يبدأ بـ 05 ويحتوي على 10 أرقام"
                    : "❌ Invalid phone number. Must start with 05 and have 10 digits";
                return RedirectToAction("Index");
            }

            var cart = GetCart();
            if (!cart.Any())
            {
                TempData["Error"] = isRTL
                    ? "🛒 عذراً، سلة المشتريات فارغة. أضف منتجات أولاً"
                    : "🛒 Sorry, your cart is empty. Please add products first";
                return RedirectToAction("Index");
            }

            try
            {
                // إنشاء ملف Excel
                var excelData = await _excelService.ExportCartToExcelAsync(cart, customerName, phoneNumber);

                // حفظ الملف مؤقتاً
                var ordersPath = Path.Combine(_environment.WebRootPath, "orders");
                if (!Directory.Exists(ordersPath)) Directory.CreateDirectory(ordersPath);

                var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                var safeCustomerName = RemoveInvalidChars(customerName);
                var fileName = $"طلب_{safeCustomerName}_{phoneNumber}_{timestamp}.xlsx";
                var filePath = Path.Combine(ordersPath, fileName);
                await System.IO.File.WriteAllBytesAsync(filePath, excelData);

                // إرسال البريد مع المرفق

                string adminEmailFromDb = _dbContext.Settings
                .OrderByDescending(s => s.Id)
                .Select(s => s.StoreEmail)
                .FirstOrDefault();

                var adminEmail = adminEmailFromDb;
                await _emailService.SendEmailWithAttachmentAsync(
                    toEmail: adminEmail,
                        subject: $"طلب جديد من {customerName}",
                        body: $"تم استلام طلب جديد من {customerName} برقم الهاتف {phoneNumber}.",

                    attachmentBytes: excelData,
                    attachmentFileName: fileName
                );

                // مسح السلة بعد الإرسال
                ClearCart();

                TempData["Success"] = isRTL
                    ? $"✅ تم إرسال طلبك بنجاح! سيتم التواصل معك قريباً على الرقم {phoneNumber}"
                    : $"✅ Your request has been submitted successfully! We'll contact you shortly at {phoneNumber}";

                return Redirect("/Cart");
            }
            catch
            {
                TempData["Error"] = isRTL
                    ? "❌ حدث خطأ أثناء إرسال الطلب. يرجى المحاولة مرة أخرى"
                    : "❌ An error occurred while submitting your request. Please try again";
                return RedirectToAction("Index");
            }
        }

        private string RemoveInvalidChars(string input)
        {
            var invalidChars = Path.GetInvalidFileNameChars();
            return new string(input.Where(c => !invalidChars.Contains(c)).ToArray());
        }


        public IActionResult GetCartCount()
        {
            var cart = GetCart();
            return Json(new
            {
                count = cart.Count,
                totalItems = cart.Sum(item => item.Quantity),
                message = $"🛒 السلة تحتوي على {cart.Count} منتجات"
            });
        }

        private List<CartItem> GetCart()
        {
            var cartJson = HttpContext.Session.GetString("Cart");
            return string.IsNullOrEmpty(cartJson)
                ? new List<CartItem>()
                : JsonSerializer.Deserialize<List<CartItem>>(cartJson);
        }

        private void SaveCart(List<CartItem> cart)
        {
            var cartJson = JsonSerializer.Serialize(cart);
            HttpContext.Session.SetString("Cart", cartJson);
        }

        private void ClearCart()
        {
            HttpContext.Session.Remove("Cart");
        }

        private string GetSafeFileName(string customerName, string phoneNumber)
        {
            var invalidChars = Path.GetInvalidFileNameChars();
            var safeName = new string(customerName
                .Where(c => !invalidChars.Contains(c))
                .ToArray())
                .Trim();

            if (string.IsNullOrWhiteSpace(safeName))
                safeName = "عميل";

            safeName = string.Join(" ", safeName.Split(' ', StringSplitOptions.RemoveEmptyEntries));

            if (safeName.Length > 50)
                safeName = safeName.Substring(0, 50);

            var cleanPhone = phoneNumber.Replace(" ", "").Replace("-", "");
            var dateStr = DateTime.Now.ToString("yyyyMMdd_HHmmss");

            return $"{safeName}_{cleanPhone}_{dateStr}.xlsx";
        }
    }
}