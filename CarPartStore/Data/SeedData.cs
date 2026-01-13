using CarPartsStore.Models;
using CarPartStore.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CarPartsStore.Data
{
    public static class SeedData
    {
        public static void Initialize(IServiceProvider serviceProvider)
        {
            using (var scope = serviceProvider.CreateScope())
            {
                var services = scope.ServiceProvider;

                try
                {
                    var context = services.GetRequiredService<ApplicationDbContext>();
                    var passwordHasher = services.GetRequiredService<IPasswordHasher<Settings>>();

                    // ===== 1. إضافة الفئات =====
                    if (!context.Categories.Any())
                    {
                        var categories = new List<Category>
                        {
                            new Category
                            {
                                NameAr = "محرك",
                                NameEn = "Engine",
                                Description = "قطع غيار المحرك"
                            },
                            new Category
                            {
                                NameAr = "نظام الفرامل",
                                NameEn = "Brake System",
                                Description = "قطع غيار الفرامل"
                            },
                            new Category
                            {
                                NameAr = "نظام الكهرباء",
                                NameEn = "Electrical System",
                                Description = "القطع الكهربائية"
                            },
                            new Category
                            {
                                NameAr = "نظام التعليق",
                                NameEn = "Suspension System",
                                Description = "قطع التعليق"
                            },
                            new Category
                            {
                                NameAr = "فلاتر",
                                NameEn = "Filters",
                                Description = "فلاتر السيارات"
                            },
                            new Category
                            {
                                NameAr = "شمعات الإشعال",
                                NameEn = "Spark Plugs",
                                Description = "شمعات الإشعال"
                            }
                        };

                        context.Categories.AddRange(categories);
                        context.SaveChanges();
                    }

                    // ===== 2. إضافة الشركات =====
                    if (!context.Companies.Any())
                    {
                        var companies = new List<Company>
                        {
                            new Company { NameAr = "تويوتا", NameEn = "Toyota" },
                            new Company { NameAr = "نيسان", NameEn = "Nissan" },
                            new Company { NameAr = "هيونداي", NameEn = "Hyundai" },
                            new Company { NameAr = "كيا", NameEn = "Kia" },
                            new Company { NameAr = "هوندا", NameEn = "Honda" },
                            new Company { NameAr = "فورد", NameEn = "Ford" },
                            new Company { NameAr = "شفروليه", NameEn = "Chevrolet" }
                        };

                        context.Companies.AddRange(companies);
                        context.SaveChanges();
                    }

                    // ===== 3. إضافة موديلات السيارات =====
                    if (!context.CarModels.Any())
                    {
                        var companies = context.Companies.ToDictionary(c => c.NameAr, c => c.Id);

                        var carModels = new List<CarModel>();

                        // تويوتا
                        carModels.AddRange(new[]
                        {
                            new CarModel { NameAr = "كورولا", NameEn = "Corolla", CompanyId = companies["تويوتا"] },
                            new CarModel { NameAr = "كامري", NameEn = "Camry", CompanyId = companies["تويوتا"] },
                            new CarModel { NameAr = "لاندكروزر", NameEn = "Land Cruiser", CompanyId = companies["تويوتا"] },
                            new CarModel { NameAr = "هايلكس", NameEn = "Hilux", CompanyId = companies["تويوتا"] }
                        });

                        // نيسان
                        carModels.AddRange(new[]
                        {
                            new CarModel { NameAr = "صني", NameEn = "Sunny", CompanyId = companies["نيسان"] },
                            new CarModel { NameAr = "باترول", NameEn = "Patrol", CompanyId = companies["نيسان"] },
                            new CarModel { NameAr = "إكس تريل", NameEn = "X-Trail", CompanyId = companies["نيسان"] },
                            new CarModel { NameAr = "قاشقاي", NameEn = "Qashqai", CompanyId = companies["نيسان"] }
                        });

                        // هيونداي
                        carModels.AddRange(new[]
                        {
                            new CarModel { NameAr = "إلنترا", NameEn = "Elantra", CompanyId = companies["هيونداي"] },
                            new CarModel { NameAr = "سوناتا", NameEn = "Sonata", CompanyId = companies["هيونداي"] },
                            new CarModel { NameAr = "توسان", NameEn = "Tucson", CompanyId = companies["هيونداي"] },
                            new CarModel { NameAr = "سانتافه", NameEn = "Santa Fe", CompanyId = companies["هيونداي"] }
                        });

                        context.CarModels.AddRange(carModels);
                        context.SaveChanges();
                    }

                    // ===== 4. إضافة إعدادات المسؤول =====
                    if (!context.Settings.Any())
                    {
                        var settings = new Settings
                        {
                            AdminUsername = "admin",
                            WhatsAppNumber = "777777777",
                            StoreEmail = "admin@store.com",
                            StoreAddress = "عنوان المتجر"
                        };

                        // تشفير كلمة المرور
                        settings.PasswordHash = passwordHasher.HashPassword(settings, "admin123");

                        context.Settings.Add(settings);
                        context.SaveChanges();
                    }

                    // ===== 5. إضافة المنتجات =====
                    if (!context.Products.Any())
                    {
                        var categories = context.Categories.ToDictionary(c => c.NameAr, c => c.Id);
                        var carModels = context.CarModels.ToDictionary(cm => cm.NameAr, cm => cm.Id);
                        var companies = context.Companies.ToDictionary(c => c.NameAr, c => c.Id);

                        var products = new List<Product>
                        {
                            new Product
                            {
                                NameAr = "فلتر هواء تويوتا كورولا",
                                NameEn = "Toyota Corolla Air Filter",
                                PartNumber = "AF-TOY-COR-001",
                                DescriptionAr = "فلتر هواء أصلي لتويوتا كورولا 2020-2023",
                                DescriptionEn = "Original air filter for Toyota Corolla 2020-2023",
                                CategoryId = categories["فلاتر"],
                                CarModelId = carModels["كورولا"],
                                CreatedDate = DateTime.Now
                            },
                            new Product
                            {
                                NameAr = "شمعات إشعال نيسان صني",
                                NameEn = "Nissan Sunny Spark Plugs",
                                PartNumber = "SP-NIS-SUN-001",
                                DescriptionAr = "شمعات إشعال لنيسان صني 2018-2022",
                                DescriptionEn = "Spark plugs for Nissan Sunny 2018-2022",
                                CategoryId = categories["شمعات الإشعال"],
                                CarModelId = carModels["صني"],
                                CreatedDate = DateTime.Now
                            },
                            new Product
                            {
                                NameAr = "فلتر هواء هيونداي إلنترا",
                                NameEn = "Hyundai Elantra Air Filter",
                                PartNumber = "AF-HYU-ELN-001",
                                DescriptionAr = "فلتر هواء لهيونداي إلنترا 2021",
                                DescriptionEn = "Air filter for Hyundai Elantra 2021",
                                CategoryId = categories["فلاتر"],
                                CarModelId = carModels["إلنترا"],
                                CreatedDate = DateTime.Now
                            },
                            new Product
                            {
                                NameAr = "شمعة إشعال تويوتا كامري",
                                NameEn = "Toyota Camry Spark Plug",
                                PartNumber = "SP-TOY-CAM-001",
                                DescriptionAr = "شمعة إشعال لتويوتا كامري 2019-2022",
                                DescriptionEn = "Spark plug for Toyota Camry 2019-2022",
                                CategoryId = categories["شمعات الإشعال"],
                                CarModelId = carModels["كامري"],
                                CreatedDate = DateTime.Now
                            }
                        };

                        context.Products.AddRange(products);
                        context.SaveChanges();
                    }

                    Console.WriteLine("✅ تم إضافة البيانات الأولية بنجاح!");
                }
                catch (Exception ex)
                {
                    var logger = services.GetRequiredService<ILogger<Program>>();
                    logger.LogError(ex, "❌ حدث خطأ أثناء إضافة البيانات الأولية");
                    throw;
                }
            }
        }
    }
}