using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SIMS.Domain.Entities;

namespace SIMS.Web.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class ExternalLoginModel : PageModel
{
    private readonly SignInManager<AppUser> _signInManager;
    private readonly ILogger<ExternalLoginModel> _logger;

    public ExternalLoginModel(SignInManager<AppUser> signInManager, ILogger<ExternalLoginModel> logger)
    {
        _signInManager = signInManager;
        _logger = logger;
    }

    public IActionResult OnGet(string provider, string? returnUrl = null)
    {
        if (!ExternalLoginConfig.IsProviderEnabled(provider))
        {
            TempData["ErrorMessage"] = $"Đăng nhập bằng {provider} chưa được cấu hình ClientId/ClientSecret trên máy chủ.";
            return RedirectToPage("./Login", new { returnUrl });
        }

        var redirectUrl = Url.Page("./ExternalLoginCallback", pageHandler: "OnGetAsync", values: new { returnUrl });
        var properties = _signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);
        return new ChallengeResult(provider, properties);
    }
}
