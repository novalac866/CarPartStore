// IExcelService.cs
using CarPartsStore.Data;
using CarPartsStore.Models;
using CarPartStore.Models;
using Microsoft.AspNetCore.Http;

namespace CarPartsStore.Services
{
    public interface IExcelService
    {
        Task<List<Product>> ImportProductsFromExcelAsync(IFormFile file, bool skipFirstRow);

        // دالة واحدة فقط (بدون ApplicationDbContext parameter)
        Task<byte[]> ExportProductsToExcelAsync(List<Product> products);

        Task<byte[]> ExportCartToExcelAsync(List<CartItem> cartItems, string customerName, string phoneNumber);
        Task<byte[]> ExportTemplateAsync();
    }
}