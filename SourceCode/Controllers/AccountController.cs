using System.Security.Claims;
using AgriTraceSystem.Data;
using AgriTraceSystem.Models;
using AgriTraceSystem.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgriTraceSystem.Controllers;

public class AccountController : Controller
{
    private readonly ApplicationDbContext _db;

    public AccountController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return User.IsInRole("Customer")
                ? RedirectToAction("History", "Trace")
                : RedirectToAction("Dashboard", "Admin");
        }

        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string password, string? returnUrl = null)
    {
        var user = await _db.Users
            .Include(u => u.Organization)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == (email ?? "").Trim().ToLower());

        if (user == null || !PasswordHelper.VerifyPassword(password ?? "", user.PasswordHash))
        {
            TempData["Error"] = "Email hoặc mật khẩu không chính xác. Vui lòng thử lại!";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        if (!user.IsActive)
        {
            TempData["Error"] = "Tài khoản này hiện đang tạm khóa bởi Quản trị viên hệ thống.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        await SignInUserAsync(user);

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        if (user.Role == "Customer")
            return RedirectToAction("History", "Trace");

        return RedirectToAction("Dashboard", "Admin");
    }

    [HttpGet]
    public IActionResult Register(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(string fullName, string email, string phoneNumber, string password, string confirmPassword, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        ViewBag.FullName = fullName;
        ViewBag.Email = email;
        ViewBag.PhoneNumber = phoneNumber;

        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            TempData["Error"] = "Vui lòng nhập đầy đủ Họ tên, Email và Mật khẩu.";
            return View();
        }

        if (password.Length < 6)
        {
            TempData["Error"] = "Mật khẩu phải có tối thiểu 6 ký tự.";
            return View();
        }

        if (password != confirmPassword)
        {
            TempData["Error"] = "Mật khẩu xác nhận không khớp.";
            return View();
        }

        string normalizedEmail = email.Trim().ToLower();
        if (await _db.Users.AnyAsync(u => u.Email.ToLower() == normalizedEmail))
        {
            TempData["Error"] = $"Email '{email.Trim()}' đã được đăng ký. Vui lòng đăng nhập!";
            return View();
        }

        var consumerOrg = await DbInitializer.EnsureConsumerOrganizationAsync(_db);

        var newCustomer = new AppUser
        {
            UserId = Guid.NewGuid().ToString(),
            FullName = fullName.Trim(),
            Email = email.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? "0900000000" : phoneNumber.Trim(),
            PasswordHash = PasswordHelper.HashPassword(password),
            Role = "Customer",
            IsActive = true,
            OrganizationId = consumerOrg.OrganizationId,
            CreatedAt = DateTime.Now
        };

        _db.Users.Add(newCustomer);
        await _db.SaveChangesAsync();

        newCustomer.Organization = consumerOrg;
        await SignInUserAsync(newCustomer);

        TempData["Success"] = $"Đăng ký thành công! Hệ thống sẽ tự động lưu lịch sử các sản phẩm bạn quét mã QR.";

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Scan", "Trace");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied()
    {
        return View();
    }

    private async Task SignInUserAsync(AppUser user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role),
            new("OrganizationId", user.OrganizationId.ToString()),
            new("OrganizationName", user.Organization?.OrganizationName ?? "Hệ thống AgriTrace"),
            new("RoleDisplay", GetVietnameseRole(user.Role))
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
            });
    }

    public static string GetVietnameseRole(string role) => role switch
    {
        "Admin" => "Ban Quản lý / Quản trị viên",
        "Producer" => "Bộ phận Sản xuất (HTX)",
        "Packager" => "Bộ phận Đóng gói & Mã QR",
        "Inspector" => "Đơn vị Kiểm định chất lượng",
        "Distributor" => "Bộ phận Phân phối / Siêu thị",
        "Customer" => "Khách hàng tiêu dùng",
        _ => role
    };
}