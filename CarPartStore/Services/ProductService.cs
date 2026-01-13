
﻿using CarPartsStore.Data;
using CarPartsStore.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CarPartStore.Models;

namespace CarPartsStore.Services
{
    public class ProductService : IProductService
    {
        private readonly ApplicationDbContext _context;

        public ProductService(ApplicationDbContext context)
        {
            _context = context;
        }

        // Existing methods remain the same...
        public async Task<IEnumerable<Product>> GetAllProductsAsync()
        {
            return await _context.Products
                .Include(p => p.Category)
                .Include(p => p.CarModel)
                .ThenInclude(cm => cm.Company)
                .OrderByDescending(p => p.CreatedDate)
                .ToListAsync();
        }

        public async Task<Product> GetProductByIdAsync(int id)
        {
            return await _context.Products
                .Include(p => p.Category)
                .Include(p => p.CarModel)
                .ThenInclude(cm => cm.Company)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<IEnumerable<Product>> GetProductsByCategoryAsync(int categoryId)
        {
            return await _context.Products
                .Include(p => p.Category)
                .Include(p => p.CarModel)
                .ThenInclude(cm => cm.Company)
                .Where(p => p.CategoryId == categoryId)
                .ToListAsync();
        }

        public async Task<IEnumerable<Product>> SearchProductsAsync(string searchTerm)
        {
            return await _context.Products
                .Include(p => p.Category)
                .Include(p => p.CarModel)
                .ThenInclude(cm => cm.Company)
                .Where(p =>
                    p.NameAr.Contains(searchTerm) ||
                    p.NameEn.Contains(searchTerm) ||
                    p.PartNumber.Contains(searchTerm) ||
                    (p.DescriptionAr != null && p.DescriptionAr.Contains(searchTerm)) ||
                    (p.DescriptionEn != null && p.DescriptionEn.Contains(searchTerm))
                )
                .ToListAsync();
        }

        public async Task AddProductAsync(Product product)
        {
            try
            {
                Console.WriteLine($"AddProductAsync - بداية: {product.PartNumber}");

                // ⭐ تأكد من أن التواريخ مضبوطة
                product.CreatedDate = DateTime.Now;
                product.UpdatedDate = null;

                _context.Products.Add(product);

                // ⭐ تحقق من عدد التغييرات المحفوظة
                var changes = await _context.SaveChangesAsync();
                Console.WriteLine($"تم حفظ المنتج - عدد التغييرات: {changes}");
            }
            catch (DbUpdateException dbEx)
            {
                // ⭐ عرض تفاصيل خطأ قاعدة البيانات
                Console.WriteLine($"خطأ في قاعدة البيانات: {dbEx.Message}");
                Console.WriteLine($"Inner Exception: {dbEx.InnerException?.Message}");
                throw new Exception($"فشل حفظ المنتج: {dbEx.InnerException?.Message ?? dbEx.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"خطأ عام: {ex.Message}");
                throw;
            }
        }

        public async Task UpdateProductAsync(Product product)
        {
            try
            {
                // ⭐ الطريقة الصحيحة: استرجاع المنتج أولاً
                var existingProduct = await _context.Products
                    .FirstOrDefaultAsync(p => p.Id == product.Id);

                if (existingProduct == null)
                {
                    throw new Exception("المنتج غير موجود");
                }

                // ⭐ تحديث الخصائص واحدة واحدة
                existingProduct.PartNumber = product.PartNumber;
                existingProduct.NameAr = product.NameAr;
                existingProduct.NameEn = product.NameEn;
                existingProduct.DescriptionAr = product.DescriptionAr;
                existingProduct.DescriptionEn = product.DescriptionEn;
                existingProduct.CategoryId = product.CategoryId;
                existingProduct.CarModelId = product.CarModelId == 0 ? null : product.CarModelId;
                existingProduct.ImageUrl = product.ImageUrl;
                existingProduct.UpdatedDate = DateTime.Now;

                // ⭐ لا تستخدم Update() هنا
                // _context.Products.Update(existingProduct); // ❌ حذف هذا

                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"خطأ في UpdateProductAsync: {ex.Message}");
                throw;
            }
        }

        public async Task DeleteProductAsync(int id)
        {
            try
            {
                Console.WriteLine($"حذف المنتج من قاعدة البيانات: {id}");

                var product = await _context.Products.FindAsync(id);
                if (product != null)
                {
                    _context.Products.Remove(product);
                    await _context.SaveChangesAsync();
                    Console.WriteLine("تم حذف المنتج بنجاح من قاعدة البيانات");
                }
                else
                {
                    Console.WriteLine($"المنتج {id} غير موجود في قاعدة البيانات");
                    throw new Exception($"المنتج {id} غير موجود");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"خطأ في DeleteProductAsync: {ex.Message}");
                throw;
            }
        }

        public async Task<IEnumerable<Category>> GetAllCategoriesAsync()
        {
            return await _context.Categories
                .Include(c => c.Children)
                .Where(c => c.ParentId == null)
                .ToListAsync();
        }

        public async Task<IEnumerable<Category>> GetMainCategoriesAsync()
        {
            return await _context.Categories
                .Where(c => c.ParentId == null)
                .ToListAsync();
        }

        public async Task<IEnumerable<Category>> GetSubCategoriesAsync(int parentId)
        {
            return await _context.Categories
                .Where(c => c.ParentId == parentId)
                .ToListAsync();
        }

        // NEW METHODS FOR COMPANIES AND CAR MODELS

        public async Task<List<Company>> GetAllCompaniesAsync()
        {
            return await _context.Companies
                .Include(c => c.CarModels)
                .OrderBy(c => c.NameAr)
                .ToListAsync();
        }

        public async Task<List<CarModel>> GetAllCarModelsAsync()
        {
            return await _context.CarModels
                .Include(cm => cm.Company)
                .Include(cm => cm.Products)
                .OrderBy(cm => cm.NameAr)
                .ToListAsync();
        }

        public async Task<Company> AddCompanyAsync(Company company)
        {
            // Check if company already exists
            var existingCompany = await _context.Companies
                .FirstOrDefaultAsync(c =>
                    c.NameAr == company.NameAr ||
                    c.NameEn == company.NameEn);

            if (existingCompany != null)
            {
                throw new Exception("الشركة موجودة بالفعل");
            }

            _context.Companies.Add(company);
            await _context.SaveChangesAsync();
            return company;
        }

        public async Task<CarModel> AddCarModelAsync(CarModel carModel)
        {
            // تحقق من وجود الشركة
            var companyExists = await _context.Companies
                .AnyAsync(c => c.Id == carModel.CompanyId);

            if (!companyExists)
            {
                throw new Exception("الشركة غير موجودة");
            }

            // التحقق من وجود الموديل مسبقاً
            var existingModel = await _context.CarModels
                .FirstOrDefaultAsync(cm =>
                    cm.NameAr == carModel.NameAr &&
                    cm.CompanyId == carModel.CompanyId);

            if (existingModel != null)
            {
                throw new Exception("الموديل موجود بالفعل لهذه الشركة");
            }

            // إنشاء كائن جديد دون خاصية Company
            var newCarModel = new CarModel
            {
                NameAr = carModel.NameAr,
                NameEn = carModel.NameEn,
                CompanyId = carModel.CompanyId,
            };

            _context.CarModels.Add(newCarModel);
            await _context.SaveChangesAsync();

            // تحميل الشركة بعد الحفظ
            await _context.Entry(newCarModel)
                .Reference(cm => cm.Company)
                .LoadAsync();

            return newCarModel;
        }

        public async Task<List<CarModel>> GetCarModelsByCompanyAsync(int companyId)
        {
            return await _context.CarModels
                .Include(cm => cm.Company)
                .Where(cm => cm.CompanyId == companyId)
                .OrderBy(cm => cm.NameAr)
                .ToListAsync();
        }

        // ===== NEW METHODS FOR CRUD OPERATIONS =====

        public async Task<bool> DeleteCompanyAsync(int companyId)
        {
            var company = await _context.Companies
                .Include(c => c.CarModels)
                .FirstOrDefaultAsync(c => c.Id == companyId);

            if (company == null)
                return false;

            // Check if there are car models associated
            if (company.CarModels.Any())
            {
                throw new Exception("لا يمكن حذف الشركة لأن لديها موديلات مرتبطة");
            }

            _context.Companies.Remove(company);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteCarModelAsync(int carModelId)
        {
            var carModel = await _context.CarModels
                .Include(cm => cm.Products)
                .FirstOrDefaultAsync(cm => cm.Id == carModelId);

            if (carModel == null)
                return false;

            // Check if there are products associated
            if (carModel.Products.Any())
            {
                throw new Exception("لا يمكن حذف الموديل لأنه مرتبط بمنتجات");
            }

            _context.CarModels.Remove(carModel);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<Company> GetCompanyByIdAsync(int id)
        {
            return await _context.Companies
                .Include(c => c.CarModels)
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<CarModel> GetCarModelByIdAsync(int id)
        {
            return await _context.CarModels
                .Include(cm => cm.Company)
                .Include(cm => cm.Products)
                .FirstOrDefaultAsync(cm => cm.Id == id);
        }

        public async Task UpdateCompanyAsync(Company company)
        {
            _context.Companies.Update(company);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateCarModelAsync(CarModel carModel)
        {
            try
            {
                Console.WriteLine($"تحديث الموديل: Id={carModel.Id}, CompanyId={carModel.CompanyId}");

                // 1. الحصول على الموديل الموجود من قاعدة البيانات
                var existingModel = await _context.CarModels
                    .FirstOrDefaultAsync(cm => cm.Id == carModel.Id);

                if (existingModel == null)
                    throw new Exception("الموديل غير موجود");

                // 2. تحديث الخصائص الأساسية فقط
                existingModel.NameAr = carModel.NameAr;
                existingModel.NameEn = carModel.NameEn;
                existingModel.CompanyId = carModel.CompanyId; // هذا أهم سطر!

                // 3. لا تقم بتحديث خاصية Company!
                // existingModel.Company = carModel.Company; // ❌ لا تفعل هذا

                // 4. تحديث تاريخ التعديل

                // 5. حفظ التغييرات
                await _context.SaveChangesAsync();

                Console.WriteLine("تم التحديث بنجاح");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"خطأ في UpdateCarModelAsync: {ex.Message}");
                throw;
            }
        }
        public async Task<CarModel> GetCarModelForEditAsync(int id)
        {
            try
            {
                var carModel = await _context.CarModels
                    .AsNoTracking() // مهم: لا نريد تتبع التغييرات
                    .FirstOrDefaultAsync(cm => cm.Id == id);

                if (carModel == null) return null;

                // إنشاء كائن جديد بدون Company
                return new CarModel
                {
                    Id = carModel.Id,
                    NameAr = carModel.NameAr,
                    NameEn = carModel.NameEn,
                    CompanyId = carModel.CompanyId
                    // لا تضف Company هنا!
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"خطأ في GetCarModelForEditAsync: {ex.Message}");
                throw;
            }
        }
        public async Task<int> GetTotalCompaniesCountAsync()
        {
            return await _context.Companies.CountAsync();
        }

        public async Task<int> GetTotalCarModelsCountAsync()
        {
            return await _context.CarModels.CountAsync();
        }
    }
}
