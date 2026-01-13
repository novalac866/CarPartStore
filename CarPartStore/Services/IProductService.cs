using CarPartsStore.Models;
using CarPartStore.Models;
using System.Collections.Generic;

namespace CarPartsStore.Services
{
    public interface IProductService
    {
        Task<IEnumerable<Product>> GetAllProductsAsync();
        Task<Product> GetProductByIdAsync(int id);
        Task<IEnumerable<Product>> GetProductsByCategoryAsync(int categoryId);
        Task<IEnumerable<Product>> SearchProductsAsync(string searchTerm);
        Task AddProductAsync(Product product);
        Task UpdateProductAsync(Product product);
        Task DeleteProductAsync(int id);
        Task<IEnumerable<Category>> GetAllCategoriesAsync();
        Task<IEnumerable<Category>> GetMainCategoriesAsync();
        Task<IEnumerable<Category>> GetSubCategoriesAsync(int parentId);

        // New methods for Companies and CarModels
        Task<List<Company>> GetAllCompaniesAsync();
        Task<List<CarModel>> GetAllCarModelsAsync();
        Task<Company> AddCompanyAsync(Company company);
        Task<CarModel> AddCarModelAsync(CarModel carModel);
        Task<List<CarModel>> GetCarModelsByCompanyAsync(int companyId);
        Task<Company> GetCompanyByIdAsync(int id);
        Task<CarModel> GetCarModelByIdAsync(int id);
        Task<CarModel> GetCarModelForEditAsync(int id);

        Task UpdateCompanyAsync(Company company);
        Task UpdateCarModelAsync(CarModel carModel);

        Task<bool> DeleteCompanyAsync(int companyId);
        Task<bool> DeleteCarModelAsync(int carModelId);

        Task<int> GetTotalCompaniesCountAsync();
        Task<int> GetTotalCarModelsCountAsync();

    }
}