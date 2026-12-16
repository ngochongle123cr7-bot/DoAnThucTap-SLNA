using Microsoft.EntityFrameworkCore;
using DoAnSLNA.Data; 
using DoAnSLNA.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddOpenApi();
builder.Services.AddMemoryCache();
builder.Services.Configure<AzureSpeechOptions>(builder.Configuration.GetSection("AzureSpeech"));
builder.Services.AddHttpClient<IAzureSpeechService, AzureSpeechService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(20);
});

// 1. ĐĂNG KÝ DATABASE Ở ĐÂY (Phải nằm trên builder.Build())
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is missing. Configure it with .NET User Secrets or the ConnectionStrings__DefaultConnection environment variable.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// Đăng ký dịch vụ băm mật khẩu bảo mật
builder.Services.AddScoped<IPasswordHasherService, PasswordHasherService>();

// Cấu hình Authentication qua Cookie
builder.Services.AddAuthentication(Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromDays(14);
        options.SlidingExpiration = true;
        options.Cookie.Name = "SLNA_AuthCookie";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
    });

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.UseStaticFiles();
app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Tự động khởi tạo tài khoản mẫu nếu chưa có
using (var scope = app.Services.CreateScope())
{
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasherService>();
        var adminPassword = builder.Configuration["SeedUsers:AdminPassword"];
        var fanPassword = builder.Configuration["SeedUsers:FanPassword"];

        if (!string.IsNullOrWhiteSpace(adminPassword) && !db.Users.Any(u => u.Username == "admin"))
        {
            var adminUser = new DoAnSLNA.Models.User
            {
                FullName = "Quản Trị Viên SLNA",
                Username = "admin",
                Email = "admin@slnafc.vn",
                PhoneNumber = "0987654321",
                Role = "Admin",
                IsActive = true,
                CreatedAt = DateTime.Now
            };
            adminUser.PasswordHash = hasher.HashPassword(adminUser, adminPassword);
            db.Users.Add(adminUser);
        }

        if (!string.IsNullOrWhiteSpace(fanPassword) && !db.Users.Any(u => u.Username == "slna_fan"))
        {
            var fanUser = new DoAnSLNA.Models.User
            {
                FullName = "Cổ Động Viên Sông Lam",
                Username = "slna_fan",
                Email = "fan@slnafc.vn",
                PhoneNumber = "0912345678",
                Role = "User",
                IsActive = true,
                CreatedAt = DateTime.Now
            };
            fanUser.PasswordHash = hasher.HashPassword(fanUser, fanPassword);
            db.Users.Add(fanUser);
        }

        db.SaveChanges();
    }
    catch (Exception ex)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        logger.LogWarning(ex, "Không thể khởi tạo tài khoản mặc định lúc khởi động ứng dụng.");
    }
}

app.Run();