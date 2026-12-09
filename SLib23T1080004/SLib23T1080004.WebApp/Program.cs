using Microsoft.AspNetCore.Localization;
using SLib23T1080004.BussinesLayer;
using SLib23T1080004.DataLayer.Interfaces;
using SLib23T1080004.DataLayer.SQLServer;
using System.Globalization;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// 1. Đăng ký DbHelper
builder.Services.AddSingleton<DbHelper>();

// 2. Đăng ký Repositories
builder.Services.AddScoped<IAuthorRepository, AuthorRepository>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<IPublisherRepository, PublisherRepository>();
builder.Services.AddScoped<ILanguageRepository, LanguageRepository>();
builder.Services.AddScoped<ILocationRepository, LocationRepository>();
builder.Services.AddScoped<IMemberTypeRepository, MemberTypeRepository>();
builder.Services.AddScoped<IBookRepository, BookRepository>();
builder.Services.AddScoped<IBookCopyRepository, BookCopyRepository>();
builder.Services.AddScoped<IMemberRepository, MemberRepository>();
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();

// 3. Đăng ký Services
builder.Services.AddScoped<AuthorService>();
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<PublisherService>();
builder.Services.AddScoped<LanguageService>();
builder.Services.AddScoped<LocationService>();
builder.Services.AddScoped<MemberTypeService>();
builder.Services.AddScoped<BookService>();
builder.Services.AddScoped<BookCopyService>();
builder.Services.AddScoped<MemberService>();
builder.Services.AddScoped<EmployeeService>();

// 4. Đăng ký Authentication (Xác thực)
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        // Tên Cookie xác thực
        options.Cookie.Name = "SLib.Auth.v2";

        // Không cho JavaScript đọc Cookie
        options.Cookie.HttpOnly = true;

        // Đường dẫn đăng nhập
        options.LoginPath = "/Account/Login";

        // Đường dẫn đăng xuất
        //options.LogoutPath = "/Account/Logout";

        // Đường dẫn khi không có quyền truy cập
        options.AccessDeniedPath = "/Account/AccessDenied";

        // Thời gian hết hạn xác thực
        options.ExpireTimeSpan = TimeSpan.FromMinutes(60);

        // Tự động gia hạn xác thực khi người dùng hoạt động
        options.SlidingExpiration = true;
    });

// 5. Đăng ký Authorization (Phân quyền)
builder.Services.AddAuthorization();

// === CẤU HÌNH CULTUREINFO VIỆT NAM ===
var supportedCultures = new[] { new CultureInfo("vi-VN") };

var localizationOptions = new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("vi-VN"),
    SupportedCultures = supportedCultures,
    SupportedUICultures = supportedCultures
};

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

// Áp dụng cấu hình ngôn ngữ Việt Nam
app.UseRequestLocalization(localizationOptions);

app.UseStaticFiles();

app.UseRouting();

// 6. Middleware Authentication (Xác thực)
app.UseAuthentication();

// 7. Middleware Authorization (Phân quyền)
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();