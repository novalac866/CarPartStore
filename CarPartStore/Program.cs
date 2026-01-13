using CarPartsStore.Data;
using CarPartsStore.Services;
using CarPartStore.Models;
using CarPartStore.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

// إضافة الخدمات للحاوية
builder.Services.AddControllersWithViews()
    .AddViewLocalization()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.MaxDepth = 64;
    });

// ⬇️ إضافة Authorization services
builder.Services.AddAuthorization();

// ⬇️ إضافة Authentication services
builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = "Cookies";
    options.DefaultChallengeScheme = "Cookies";
})
.AddCookie("Cookies", options =>
{
    options.LoginPath = "/Admin/Login";
    options.AccessDeniedPath = "/Admin/Login";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
});

// إضافة خدمة التوطين
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");

// تكوين قاعدة البيانات مع SQL Server
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseSqlServer(connectionString);

    if (builder.Environment.IsDevelopment())
    {
        options.EnableSensitiveDataLogging();
        options.EnableDetailedErrors();
    }
});

// إضافة الخدمات المخصصة
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IExcelService, ExcelService>();
builder.Services.AddScoped<ISettingsService, SettingsService>();
// إضافة خدمة البريد الإلكتروني
builder.Services.AddScoped<IEmailService, EmailService>();


// إضافة PasswordHasher
builder.Services.AddScoped<IPasswordHasher<Settings>, PasswordHasher<Settings>>();

// تكوين الجلسة
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = "CarPartsStore.Session";
    options.Cookie.SameSite = SameSiteMode.Strict;
});

// إضافة ذاكرة موزعة للتخزين المؤقت
builder.Services.AddDistributedMemoryCache();
builder.Services.AddHttpContextAccessor();

// تكوين التسجيل
builder.Services.AddLogging(logging =>
{
    logging.ClearProviders();
    logging.AddConsole();
    logging.AddDebug();
    logging.AddConfiguration(builder.Configuration.GetSection("Logging"));
});

// إضافة خدمة الـ CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        builder =>
        {
            builder.AllowAnyOrigin()
                   .AllowAnyMethod()
                   .AllowAnyHeader();
        });
});

var app = builder.Build();

// تكوين خط أنابيب الطلبات HTTP
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
else
{
    app.UseDeveloperExceptionPage();

    // في بيئة التطوير فقط: إضافة البيانات الأولية
    using (var scope = app.Services.CreateScope())
    {
        var services = scope.ServiceProvider;
        try
        {
            var context = services.GetRequiredService<ApplicationDbContext>();

            // استخدام EnsureCreated لإنشاء الجداول إذا لم تكن موجودة
            context.Database.EnsureCreated();

            // استدعاء SeedData مع service provider صحيح
            SeedData.Initialize(services);

            Console.WriteLine("✅ تم إنشاء قاعدة البيانات وإضافة البيانات الأولية بنجاح");
        }
        catch (Exception ex)
        {
            var logger = services.GetRequiredService<ILogger<Program>>();
            logger.LogError(ex, "❌ حدث خطأ أثناء إنشاء قاعدة البيانات أو إضافة البيانات الأولية");
        }
    }
}

// تكوين التوطين
var supportedCultures = new[]
{
    new CultureInfo("ar"),
    new CultureInfo("en")
};

app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("ar"),
    SupportedCultures = supportedCultures,
    SupportedUICultures = supportedCultures,
    RequestCultureProviders = new List<IRequestCultureProvider>
    {
        new QueryStringRequestCultureProvider(),
        new CookieRequestCultureProvider(),
        new AcceptLanguageHeaderRequestCultureProvider()
    }
});

// تمكين CORS
app.UseCors("AllowAll");

// تمكين إعادة التوجيه لـ HTTPS
app.UseHttpsRedirection();

// تمكين الملفات الثابتة (wwwroot)
app.UseStaticFiles();

// تمكين الجلسة
app.UseSession();

// تمكين التوجيه
app.UseRouting();

// تمكين المصادقة والتفويض
app.UseAuthentication();
app.UseAuthorization();

// ===== إضافة الروتات الخاصة بـ Admin =====

// 1. Route عام لجميع صفحات Admin
app.MapControllerRoute(
    name: "admin-area",
    pattern: "Admin/{controller}/{action}/{id?}",
    defaults: new { controller = "Admin", action = "Dashboard" });

// 2. Routes محددة للتأكد من عملها
app.MapControllerRoute(
    name: "companies-index",
    pattern: "Admin/Companies",
    defaults: new { controller = "Companies", action = "Index" });

app.MapControllerRoute(
    name: "companies-create",
    pattern: "Admin/Companies/Create",
    defaults: new { controller = "Companies", action = "Create" });

app.MapControllerRoute(
    name: "companies-edit",
    pattern: "Admin/Companies/Edit/{id}",
    defaults: new { controller = "Companies", action = "Edit" });

app.MapControllerRoute(
    name: "carmodels-index",
    pattern: "Admin/CarModels",
    defaults: new { controller = "CarModels", action = "Index" });

app.MapControllerRoute(
    name: "carmodels-create",
    pattern: "Admin/CarModels/Create",
    defaults: new { controller = "CarModels", action = "Create" });

app.MapControllerRoute(
    name: "carmodels-edit",
    pattern: "Admin/CarModels/Edit/{id}",
    defaults: new { controller = "CarModels", action = "Edit" });

// 3. Routes للإدارة العامة
app.MapControllerRoute(
    name: "admin-dashboard",
    pattern: "Admin/Dashboard",
    defaults: new { controller = "Admin", action = "Dashboard" });

app.MapControllerRoute(
    name: "admin-products",
    pattern: "Admin/Products",
    defaults: new { controller = "Admin", action = "Products" });

app.MapControllerRoute(
    name: "admin-addproduct",
    pattern: "Admin/AddProduct",
    defaults: new { controller = "Admin", action = "AddProduct" });

app.MapControllerRoute(
    name: "admin-editproduct",
    pattern: "Admin/EditProduct/{id}",
    defaults: new { controller = "Admin", action = "EditProduct" });

app.MapControllerRoute(
    name: "admin-login",
    pattern: "Admin/Login",
    defaults: new { controller = "Admin", action = "Login" });

app.MapControllerRoute(
    name: "admin-logout",
    pattern: "Admin/Logout",
    defaults: new { controller = "Admin", action = "Logout" });

app.MapControllerRoute(
    name: "admin-settings",
    pattern: "Admin/Settings",
    defaults: new { controller = "Admin", action = "Settings" });

app.MapControllerRoute(
    name: "admin-importexcel",
    pattern: "Admin/ImportExcel",
    defaults: new { controller = "Admin", action = "ImportExcel" });

app.MapControllerRoute(
    name: "admin-exportproducts",
    pattern: "Admin/ExportProducts",
    defaults: new { controller = "Admin", action = "ExportProducts" });

// ===== نهاية إضافة الروتات =====

// تعيين نقاط النهاية الرئيسية
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// نقطة نهاية للتحقق من صحة التطبيق
app.MapGet("/api/health", () =>
{
    return Results.Ok(new
    {
        status = "Healthy",
        timestamp = DateTime.Now,
        appName = "Car Parts Store",
        version = "1.0.0"
    });
});

// نقطة نهاية للتحقق من اتصال قاعدة البيانات
app.MapGet("/api/db-health", async (ApplicationDbContext context) =>
{
    try
    {
        var canConnect = await context.Database.CanConnectAsync();
        var categoriesCount = await context.Categories.CountAsync();
        var productsCount = await context.Products.CountAsync();

        return Results.Ok(new
        {
            database = "Connected",
            categories = categoriesCount,
            products = productsCount,
            timestamp = DateTime.Now
        });
    }
    catch (Exception ex)
    {
        return Results.Problem($"Database connection failed: {ex.Message}");
    }
});

// عرض معلومات بدء التشغيل
Console.WriteLine("🚀 بدء تشغيل متجر قطع غيار السيارات");
Console.WriteLine($"🎯 البيئة: {app.Environment.EnvironmentName}");
Console.WriteLine($"🌐 الثقافة الافتراضية: العربية");
Console.WriteLine($"🗄️  اتصال قاعدة البيانات: {connectionString}");
Console.WriteLine($"🔗 التطبيق يعمل على:");
Console.WriteLine($"   - http://localhost:5000");
Console.WriteLine($"   - https://localhost:5001");
Console.WriteLine("======================================");

// تشغيل التطبيق
app.Run();