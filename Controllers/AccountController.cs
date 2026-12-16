using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DoAnSLNA.Data;
using DoAnSLNA.Models;
using DoAnSLNA.Services;
using DoAnSLNA.ViewModels;

namespace DoAnSLNA.Controllers;

public class AccountController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        ApplicationDbContext context,
        IPasswordHasherService passwordHasher,
        ILogger<AccountController> logger)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    // ==========================================
    // GET: /Account/Login
    // ==========================================
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectByCurrentRole();
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    // ==========================================
    // POST: /Account/Login
    // ==========================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        ViewData["ReturnUrl"] = model.ReturnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var normalizedInput = model.UsernameOrEmail.Trim().ToLower();

        // Tìm người dùng theo Username hoặc Email
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Username.ToLower() == normalizedInput || u.Email.ToLower() == normalizedInput);

        if (user == null)
        {
            ModelState.AddModelError(string.Empty, "Tài khoản hoặc email không tồn tại trong hệ thống.");
            return View(model);
        }

        if (!user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "Tài khoản của bạn hiện đang bị khóa. Vui lòng liên hệ ban quản trị.");
            return View(model);
        }

        // Kiểm tra mật khẩu
        bool isPasswordValid;
        try
        {
            isPasswordValid = _passwordHasher.VerifyPassword(user, user.PasswordHash, model.Password);
        }
        catch (FormatException ex)
        {
            _logger.LogError(ex, "Password hash for user {UserId} is malformed.", user.UserId);
            ModelState.AddModelError(string.Empty, "Thông tin xác thực tài khoản bị lỗi. Vui lòng liên hệ quản trị viên để đặt lại mật khẩu.");
            return View(model);
        }

        if (!isPasswordValid)
        {
            ModelState.AddModelError(string.Empty, "Mật khẩu không chính xác. Vui lòng thử lại.");
            return View(model);
        }

        // Cập nhật thời gian đăng nhập lần cuối
        user.LastLoginAt = DateTime.Now;
        await _context.SaveChangesAsync();

        // Chuẩn hóa vai trò để phân luồng & kiểm tra quyền [Authorize(Roles = "Admin")] chính xác
        var normalizedRole = string.Equals(user.Role?.Trim(), "Admin", StringComparison.OrdinalIgnoreCase)
            ? "Admin"
            : (string.IsNullOrWhiteSpace(user.Role) ? "User" : user.Role.Trim());

        // Thiết lập Claims
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim("Username", user.Username),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, normalizedRole)
        };

        if (!string.IsNullOrEmpty(user.PhoneNumber))
        {
            claims.Add(new Claim(ClaimTypes.MobilePhone, user.PhoneNumber));
        }

        var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        var authProperties = new AuthenticationProperties
        {
            IsPersistent = model.RememberMe,
            ExpiresUtc = model.RememberMe ? DateTimeOffset.UtcNow.AddDays(14) : DateTimeOffset.UtcNow.AddHours(8)
        };

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(claimsIdentity),
            authProperties);

        TempData["SuccessMessage"] = $"Chào mừng bạn trở lại, {user.FullName}!";

        if (normalizedRole == "Admin")
        {
            if (!string.IsNullOrEmpty(model.ReturnUrl) &&
                Url.IsLocalUrl(model.ReturnUrl) &&
                model.ReturnUrl.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase))
            {
                return Redirect(model.ReturnUrl);
            }

            return RedirectToAction("Index", "Admin");
        }

        if (!string.IsNullOrEmpty(model.ReturnUrl) &&
            Url.IsLocalUrl(model.ReturnUrl) &&
            !model.ReturnUrl.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase))
        {
            return Redirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    // ==========================================
    // GET: /Account/Register
    // ==========================================
    [HttpGet]
    public IActionResult Register(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectByCurrentRole();
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View(new RegisterViewModel { ReturnUrl = returnUrl });
    }

    // ==========================================
    // POST: /Account/Register
    // ==========================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        ViewData["ReturnUrl"] = model.ReturnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var normalizedUsername = model.Username.Trim().ToLower();
        var normalizedEmail = model.Email.Trim().ToLower();

        // Kiểm tra xem tên đăng nhập đã được sử dụng chưa
        bool usernameExists = await _context.Users
            .AnyAsync(u => u.Username.ToLower() == normalizedUsername);

        if (usernameExists)
        {
            ModelState.AddModelError("Username", "Tên tài khoản này đã được sử dụng. Vui lòng chọn tên khác.");
            return View(model);
        }

        // Kiểm tra xem email đã được sử dụng chưa
        bool emailExists = await _context.Users
            .AnyAsync(u => u.Email.ToLower() == normalizedEmail);

        if (emailExists)
        {
            ModelState.AddModelError("Email", "Địa chỉ email này đã được đăng ký trong hệ thống.");
            return View(model);
        }

        // Tạo User mới
        var newUser = new User
        {
            FullName = model.FullName.Trim(),
            Username = model.Username.Trim(),
            Email = normalizedEmail,
            PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber) ? null : model.PhoneNumber.Trim(),
            Role = "User",
            IsActive = true,
            CreatedAt = DateTime.Now
        };

        newUser.PasswordHash = _passwordHasher.HashPassword(newUser, model.Password);

        _context.Users.Add(newUser);
        await _context.SaveChangesAsync();

        // Tự động đăng nhập sau khi đăng ký thành công
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, newUser.UserId.ToString()),
            new Claim(ClaimTypes.Name, newUser.FullName),
            new Claim("Username", newUser.Username),
            new Claim(ClaimTypes.Email, newUser.Email),
            new Claim(ClaimTypes.Role, newUser.Role)
        };

        if (!string.IsNullOrEmpty(newUser.PhoneNumber))
        {
            claims.Add(new Claim(ClaimTypes.MobilePhone, newUser.PhoneNumber));
        }

        var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(claimsIdentity),
            new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7) });

        TempData["SuccessMessage"] = "Đăng ký tài khoản Hội Cổ Động Viên SLNA thành công! Chúc bạn có trải nghiệm tuyệt vời.";

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    // ==========================================
    // POST / GET: /Account/Logout
    // ==========================================
    [HttpPost]
    [HttpGet]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["SuccessMessage"] = "Bạn đã đăng xuất thành công.";
        return RedirectToAction("Index", "Home");
    }

    // ==========================================
    // GET: /Account/Profile
    // ==========================================
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdStr, out int userId))
        {
            return RedirectToAction("Login");
        }

        var user = await _context.Users.FindAsync(userId);
        if (user == null)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        var model = new UserProfileViewModel
        {
            UserId = user.UserId,
            FullName = user.FullName,
            Username = user.Username,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            Role = user.Role,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt
        };

        return View(model);
    }

    // ==========================================
    // GET: /Account/AccessDenied
    // ==========================================
    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

    private IActionResult RedirectByCurrentRole()
    {
        return User.IsInRole("Admin")
            ? RedirectToAction("Index", "Admin")
            : RedirectToAction("Index", "Home");
    }
}
