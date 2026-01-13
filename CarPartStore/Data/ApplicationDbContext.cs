using CarPartsStore.Models;
using CarPartStore.Models;
using Microsoft.EntityFrameworkCore;

namespace CarPartsStore.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Product> Products { get; set; }
        public DbSet<Category> Categories { get; set; }

        // أضف هذين الجدولين الجدد
        public DbSet<Company> Companies { get; set; }
        public DbSet<CarModel> CarModels { get; set; }
        public DbSet<Settings> Settings { get; set; }
        public DbSet<Offers> Offers { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // 1. ParentId يجب أن يكون NULL للتصنيفات الرئيسية
            modelBuilder.Entity<Category>()
                .Property(c => c.ParentId)
                .IsRequired(false);

            // 2. تكوين العلاقة
            modelBuilder.Entity<Category>()
                .HasOne(c => c.Parent)
                .WithMany(c => c.Children)
                .HasForeignKey(c => c.ParentId)
                .OnDelete(DeleteBehavior.Restrict);

            // 3. تكوين العلاقة مع المنتجات
            modelBuilder.Entity<Product>()
                .HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // 4. تكوين العلاقات الجديدة
            modelBuilder.Entity<CarModel>()
                .HasOne(cm => cm.Company)
                .WithMany(c => c.CarModels)
                .HasForeignKey(cm => cm.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Product>()
                .HasOne(p => p.CarModel)
                .WithMany(cm => cm.Products)
                .HasForeignKey(p => p.CarModelId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Offers>()
                .HasOne(o => o.Product)
                .WithMany() // إذا لم يكن لديك خاصية Offers في Product
                .HasForeignKey(o => o.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}