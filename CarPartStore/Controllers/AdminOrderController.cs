using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Hosting;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using CarPartsStore.Filters;

namespace CarPartsStore.Controllers
{
    [AdminOnly]
    public class AdminOrderController : Controller
    {
        private readonly IWebHostEnvironment _environment;
        private readonly bool _isRTL;

        public AdminOrderController(IWebHostEnvironment environment)
        {
            _environment = environment;
            _isRTL = System.Globalization.CultureInfo.CurrentCulture.TextInfo.IsRightToLeft;
        }

        // GET: AdminOrder
        public IActionResult Index()
        {
            try
            {
                var ordersPath = Path.Combine(_environment.WebRootPath, "orders");

                if (!Directory.Exists(ordersPath))
                {
                    Directory.CreateDirectory(ordersPath);
                }

                var files = Directory.GetFiles(ordersPath, "*.xlsx")
                    .Select(f => new FileInfo(f))
                    .OrderByDescending(f => f.CreationTime)
                    .ToList();

                ViewBag.NewOrdersCount = files
                    .Where(f => f.CreationTime > DateTime.Now.AddDays(-1))
                    .Count();

                ViewBag.TotalOrders = files.Count;

                return View(files);
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
                return View(new List<FileInfo>());
            }
        }

        // GET: AdminOrder/Download/fileName
        public IActionResult Download(string fileName)
        {
            try
            {
                if (string.IsNullOrEmpty(fileName))
                {
                    TempData["Error"] = "اسم الملف غير صالح";
                    return RedirectToAction("Index");
                }

                var filePath = Path.Combine(_environment.WebRootPath, "orders", fileName);

                if (!System.IO.File.Exists(filePath))
                {
                    TempData["Error"] = "الملف غير موجود";
                    return RedirectToAction("Index");
                }

                var fileBytes = System.IO.File.ReadAllBytes(filePath);
                return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"حدث خطأ: {ex.Message}";
                return RedirectToAction("Index");
            }
        }

        // POST: AdminOrder/Delete
        [HttpPost]
        public IActionResult Delete(string fileName)
        {
            try
            {
                if (string.IsNullOrEmpty(fileName))
                {
                    return Json(new { success = false, message = "اسم الملف غير صالح" });
                }

                var filePath = Path.Combine(_environment.WebRootPath, "orders", fileName);

                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                    return Json(new
                    {
                        success = true,
                        message = _isRTL ? "تم حذف الطلب بنجاح" : "Order deleted successfully"
                    });
                }

                return Json(new { success = false, message = "الملف غير موجود" });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = $"حدث خطأ: {ex.Message}"
                });
            }
        }

        // POST: AdminOrder/DeleteOldOrders
        [HttpPost]
        public IActionResult DeleteOldOrders()
        {
            try
            {
                var ordersPath = Path.Combine(_environment.WebRootPath, "orders");

                if (!Directory.Exists(ordersPath))
                {
                    return Json(new { success = false, message = "لا يوجد طلبات" });
                }

                var oldFiles = Directory.GetFiles(ordersPath, "*.xlsx")
                    .Select(f => new FileInfo(f))
                    .Where(f => f.CreationTime < DateTime.Now.AddDays(-30))
                    .ToList();

                int deletedCount = 0;
                foreach (var file in oldFiles)
                {
                    file.Delete();
                    deletedCount++;
                }

                return Json(new
                {
                    success = true,
                    message = _isRTL ? $"تم حذف {deletedCount} طلب قديم" : $"Deleted {deletedCount} old orders"
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = $"حدث خطأ: {ex.Message}"
                });
            }
        }

        // POST: AdminOrder/GetOrderInfo
        [HttpPost]
        public IActionResult GetOrderInfo(string fileName)
        {
            try
            {
                if (string.IsNullOrEmpty(fileName))
                {
                    return Json(new { success = false, message = "اسم الملف غير صالح" });
                }

                var filePath = Path.Combine(_environment.WebRootPath, "orders", fileName);
                var fileInfo = new FileInfo(filePath);

                var parts = fileName.Replace(".xlsx", "").Split('_');

                var info = new
                {
                    customerName = parts.Length > 1 ? parts[1] : "غير معروف",
                    phoneNumber = parts.Length > 2 ? parts[2] : "غير معروف",
                    orderDate = fileInfo.CreationTime.ToString("yyyy/MM/dd HH:mm"),
                    fileSize = (fileInfo.Length / 1024) + " KB",
                    fileName = fileName
                };

                return Json(new { success = true, data = info });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = $"حدث خطأ: {ex.Message}"
                });
            }
        }
    }
}