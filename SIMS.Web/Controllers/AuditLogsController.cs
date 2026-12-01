using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Interfaces;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Administrator")]
public class AuditLogsController : Controller
{
    private readonly IAuditService _auditService;

    public AuditLogsController(IAuditService auditService)
    {
        _auditService = auditService;
    }

    public async Task<IActionResult> Index(string? search, string? action)
    {
        var logs = await _auditService.GetLogsAsync(search, action);
        ViewBag.Search = search;
        ViewBag.SelectedAction = action;
        return View(logs);
    }
}
