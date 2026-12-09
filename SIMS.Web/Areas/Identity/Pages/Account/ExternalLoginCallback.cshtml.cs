using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SIMS.Domain.Entities;
using SIMS.Persistence.Data;

namespace SIMS.Web.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class ExternalLoginCallbackModel : PageModel
{
    private readonly SignInManager<AppUser> _signInManager;
    private readonly UserManager<AppUser> _userManager;
    private readonly ApplicationDbContext _db;
    private readonly ILogger<ExternalLoginCallbackModel> _logger;

    public ExternalLoginCallbackModel(
        SignInManager<AppUser> signInManager,
        UserManager<AppUser> userManager,
        ApplicationDbContext db,
        ILogger<ExternalLoginCallbackModel> logger)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _db = db;
        _logger = logger;
    }

    public async Task<IActionResult> OnGetAsync(string? returnUrl = null, string? remoteError = null)
    {
        if (remoteError != null)
        {
            TempData["ErrorMessage"] = $"Đăng nhập bằng {remoteError} không thành công.";
            return RedirectToPage("./Login", new { returnUrl });
        }

        var info = await _signInManager.GetExternalLoginInfoAsync();
        if (info == null)
        {
            TempData["ErrorMessage"] = "Không nhận được thông tin đăng nhập từ nhà cung cấp.";
            return RedirectToPage("./Login", new { returnUrl });
        }

        var signInResult = await _signInManager.ExternalLoginSignInAsync(
            info.LoginProvider, info.ProviderKey, isPersistent: false, bypassTwoFactor: true);

        if (signInResult.Succeeded)
        {
            var existingUser = await _userManager.FindByLoginAsync(info.LoginProvider, info.ProviderKey);
            if (existingUser != null)
            {
                var roleAssigned = await EnsureRoleAndProfileAsync(existingUser, existingUser.Email ?? string.Empty);
                if (roleAssigned)
                {
                    await _signInManager.RefreshSignInAsync(existingUser);
                }
            }

            _logger.LogInformation("User logged in with {Provider}.", info.LoginProvider);
            return LocalRedirect(SafeReturnUrl(returnUrl));
        }

        var email = info.Principal.FindFirstValue(ClaimTypes.Email)
                    ?? info.Principal.FindFirstValue("email")
                    ?? string.Empty;

        if (string.IsNullOrWhiteSpace(email))
        {
            TempData["ErrorMessage"] = $"Tài khoản {info.LoginProvider} không cung cấp địa chỉ email. Vui lòng bật chia sẻ email hoặc dùng tài khoản khác.";
            return RedirectToPage("./Login", new { returnUrl });
        }

        var user = await _userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = await CreateUserAsync(info, email);
            if (user == null)
            {
                TempData["ErrorMessage"] = $"Không thể tạo tài khoản từ đăng nhập {info.LoginProvider}.";
                return RedirectToPage("./Login", new { returnUrl });
            }
        }

        var existingLogins = await _userManager.GetLoginsAsync(user);
        if (!existingLogins.Any(l => l.LoginProvider == info.LoginProvider && l.ProviderKey == info.ProviderKey))
        {
            await _userManager.AddLoginAsync(user, info);
        }

        await EnsureRoleAndProfileAsync(user, email);

        await _signInManager.SignInAsync(user, isPersistent: false);
        return LocalRedirect(SafeReturnUrl(returnUrl));
    }

    private async Task<AppUser?> CreateUserAsync(ExternalLoginInfo info, string email)
    {
        var fullName = info.Principal.FindFirstValue(ClaimTypes.Name) ?? email;
        var parts = fullName.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);

        var user = new AppUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = parts.Length > 0 ? parts[0] : email,
            LastName = parts.Length > 1 ? parts[1] : string.Empty
        };

        var result = await _userManager.CreateAsync(user);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) _logger.LogError("Create user error: {Error}", error.Description);
            return null;
        }

        var role = ExternalLoginConfig.ResolveRole(email);
        await _userManager.AddToRoleAsync(user, role);

        if (role == "Student")
        {
            await EnsureStudentProfileAsync(user);
        }

        _logger.LogInformation("Created account {Email} via {Provider} with role {Role}.", email, info.LoginProvider, role);
        return user;
    }

    private async Task<bool> EnsureRoleAndProfileAsync(AppUser user, string email)
    {
        var roleAssigned = false;
        var roles = await _userManager.GetRolesAsync(user);
        if (roles.Count == 0)
        {
            var role = ExternalLoginConfig.ResolveRole(email);
            var roleResult = await _userManager.AddToRoleAsync(user, role);
            if (roleResult.Succeeded)
            {
                roleAssigned = true;
                roles = new List<string> { role };
            }
            else
            {
                foreach (var error in roleResult.Errors)
                    _logger.LogError("AddToRole error for {Email}: {Error}", email, error.Description);
            }
        }

        if (roles.Any(r => string.Equals(r, "Student", StringComparison.OrdinalIgnoreCase)))
        {
            await EnsureStudentProfileAsync(user);
        }

        return roleAssigned;
    }

    private async Task EnsureStudentProfileAsync(AppUser user)
    {
        if (await _db.Students.AnyAsync(s => s.UserId == user.Id && !s.IsDeleted)) return;

        var department = await _db.Departments.FirstOrDefaultAsync(d => !d.IsDeleted);
        if (department == null) return;

        _db.Students.Add(new Student
        {
            UserId = user.Id,
            StudentId = await GenerateStudentIdAsync(department.Id),
            DateOfBirth = DateTime.Today.AddYears(-20),
            Address = string.Empty,
            EnrollmentDate = DateTime.UtcNow,
            DepartmentId = department.Id
        });
        await _db.SaveChangesAsync();
    }

    private async Task<string> GenerateStudentIdAsync(Guid departmentId)
    {
        var department = await _db.Departments.FindAsync(departmentId);
        var prefix = string.IsNullOrWhiteSpace(department?.Code) ? "ST" : department.Code.ToUpperInvariant();

        for (var i = 0; i < 50; i++)
        {
            var candidate = $"{prefix}{Random.Shared.Next(10000, 99999)}";
            if (!await _db.Students.AnyAsync(s => s.StudentId == candidate)) return candidate;
        }
        return $"{prefix}{Guid.NewGuid().ToString("N")[..8]}";
    }

    private string SafeReturnUrl(string? returnUrl)
    {
        return !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : "/";
    }
}
