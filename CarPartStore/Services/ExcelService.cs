using CarPartsStore.Data;
using CarPartsStore.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CarPartStore.Models;

namespace CarPartsStore.Services
{
    public class ExcelService : IExcelService
    {
        private readonly ApplicationDbContext _context;

        public ExcelService(ApplicationDbContext context)
        {
            _context = context;
        }

        // دالة التصدير الرئيسية - واحدة فقط
        public async Task<byte[]> ExportProductsToExcelAsync(List<Product> products)
        {
            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("المنتجات");
            worksheet.RightToLeft = true;

            // العناوين
            var headers = new string[]
            {
                "رقم المنتج", "الاسم بالعربي", "الاسم بالإنجليزي",
                "الوصف بالعربي", "الوصف بالإنجليزي", "التصنيف", "نوع السيارة"
            };

            // كتابة العناوين
            for (int col = 0; col < headers.Length; col++)
            {
                var cell = worksheet.Cell(1, col + 1);
                cell.Value = headers[col];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.LightBlue;
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            }

            // جلب أسماء التصنيفات والموديلات
            var categoryIds = products.Select(p => p.CategoryId).Distinct().ToList();
            var categories = await _context.Categories
                .Where(c => categoryIds.Contains(c.Id))
                .ToDictionaryAsync(c => c.Id, c => c.NameAr ?? c.NameEn ?? "غير محدد");

            var carModelIds = products.Where(p => p.CarModelId.HasValue)
                                     .Select(p => p.CarModelId.Value)
                                     .Distinct()
                                     .ToList();
            var carModels = await _context.CarModels
                .Where(m => carModelIds.Contains(m.Id))
                .ToDictionaryAsync(m => m.Id, m => m.NameAr ?? m.NameEn ?? "غير محدد");

            // كتابة البيانات
            for (int i = 0; i < products.Count; i++)
            {
                var product = products[i];
                int row = i + 2;

                worksheet.Cell(row, 1).Value = product.PartNumber ?? "-";
                worksheet.Cell(row, 2).Value = product.NameAr ?? "-";
                worksheet.Cell(row, 3).Value = product.NameEn ?? "-";
                worksheet.Cell(row, 4).Value = product.DescriptionAr ?? "-";
                worksheet.Cell(row, 5).Value = product.DescriptionEn ?? "-";

                // اسم التصنيف بدلاً من رقمه
                string categoryName = categories.TryGetValue(product.CategoryId, out var catName)
                    ? catName
                    : "غير محدد";
                worksheet.Cell(row, 6).Value = categoryName;

                // اسم الموديل بدلاً من رقمه
                string carModelName = "غير محدد";
                if (product.CarModelId.HasValue &&
                    carModels.TryGetValue(product.CarModelId.Value, out var modelName))
                {
                    carModelName = modelName;
                }
                worksheet.Cell(row, 7).Value = carModelName;

                // تنسيق الصفوف
                if (i % 2 == 0)
                {
                    worksheet.Row(row).Style.Fill.BackgroundColor = XLColor.WhiteSmoke;
                }
            }

            // ضبط الأبعاد
            worksheet.Columns().AdjustToContents();

            // تذييل
            int lastRow = products.Count + 3;
            worksheet.Cell(lastRow, 1).Value =
                $"عدد المنتجات: {products.Count} | تاريخ التصدير: {DateTime.Now:yyyy/MM/dd HH:mm}";
            worksheet.Range(lastRow, 1, lastRow, 7).Merge();
            worksheet.Row(lastRow).Style.Font.Italic = true;

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        public async Task<List<Product>> ImportProductsFromExcelAsync(IFormFile file, bool skipFirstRow)
        {
            var products = new List<Product>();

            using (var stream = new MemoryStream())
            {
                await file.CopyToAsync(stream);

                using (var workbook = new XLWorkbook(stream))
                {
                    var worksheet = workbook.Worksheet(1);
                    var rows = worksheet.RowsUsed();

                    int startRow = skipFirstRow ? 2 : 1;

                    for (int row = startRow; row <= rows.Count(); row++)
                    {
                        try
                        {
                            var partNumber = worksheet.Cell(row, 1).GetValue<string>()?.Trim() ?? "";
                            var nameAr = worksheet.Cell(row, 2).GetValue<string>()?.Trim() ?? "";
                            var nameEn = worksheet.Cell(row, 3).GetValue<string>()?.Trim() ?? "";
                            var descriptionAr = worksheet.Cell(row, 4).GetValue<string>()?.Trim() ?? "";
                            var descriptionEn = worksheet.Cell(row, 5).GetValue<string>()?.Trim() ?? "";

                            // التحويل الآمن لـ CategoryId
                            int categoryId = 0;
                            var categoryIdCell = worksheet.Cell(row, 6);

                            if (!categoryIdCell.IsEmpty())
                            {
                                if (categoryIdCell.Value.Type == XLDataType.Number)
                                {
                                    categoryId = Convert.ToInt32(categoryIdCell.GetValue<double>());
                                }
                                else if (categoryIdCell.Value.Type == XLDataType.Text)
                                {
                                    var categoryIdText = categoryIdCell.GetValue<string>()?.Trim();
                                    if (int.TryParse(categoryIdText, out int parsedId))
                                    {
                                        categoryId = parsedId;
                                    }
                                }
                            }

                            if (!string.IsNullOrEmpty(partNumber) && !string.IsNullOrEmpty(nameAr))
                            {
                                var product = new Product
                                {
                                    PartNumber = partNumber,
                                    NameAr = nameAr,
                                    NameEn = nameEn,
                                    DescriptionAr = descriptionAr,
                                    DescriptionEn = descriptionEn,
                                    CategoryId = categoryId,
                                    CreatedDate = DateTime.Now
                                };

                                products.Add(product);
                            }
                        }
                        catch (Exception ex)
                        {
                            continue;
                        }
                    }
                }
            }

            return products;
        }

        public async Task<byte[]> ExportCartToExcelAsync(List<CartItem> cartItems, string customerName, string phoneNumber)
        {
            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("طلب قطع غيار");
                worksheet.RightToLeft = true;





                // العناوين
                string[] headers = {
                     "رقم القطعة", "الكمية"
                };

                int headerRow = 1;
                for (int i = 0; i < headers.Length; i++)
                {
                    var cell = worksheet.Cell(headerRow, i + 1);
                    cell.Value = headers[i];
                    cell.Style.Font.Bold = true;
                }

                // البيانات
                int dataStartRow = headerRow + 1;
                for (int i = 0; i < cartItems.Count; i++)
                {
                    int row = dataStartRow + i;
                    var item = cartItems[i];

                    worksheet.Cell(row, 1).Value = item.PartNumber ?? "";
                    worksheet.Cell(row, 2).Value = item.Quantity;
                }



                // ضبط العرض
                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return await Task.FromResult(stream.ToArray());
                }
            }
        }

        public async Task<byte[]> ExportTemplateAsync()
        {
            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("نموذج الاستيراد");
                worksheet.RightToLeft = true;

                // العنوان
                worksheet.Cell(1, 1).Value = "نموذج استيراد المنتجات";
                worksheet.Cell(1, 1).Style.Font.Bold = true;

                // العناوين
                string[] headers = {
                    "PartNumber", "NameAr", "NameEn", "CategoryId"
                };

                int headerRow = 3;
                for (int i = 0; i < headers.Length; i++)
                {
                    var cell = worksheet.Cell(headerRow, i + 1);
                    cell.Value = headers[i];
                    cell.Style.Font.Bold = true;
                }

                // مثال
                worksheet.Cell(headerRow + 1, 1).Value = "ABC-123";
                worksheet.Cell(headerRow + 1, 2).Value = "فلتر هواء";
                worksheet.Cell(headerRow + 1, 3).Value = "Air Filter";
                worksheet.Cell(headerRow + 1, 4).Value = 1;

                // ضبط العرض
                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return await Task.FromResult(stream.ToArray());
                }
            }
        }
    }
}