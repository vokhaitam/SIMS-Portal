using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Interfaces;
using System.Security.Claims;

namespace SIMS.Web.Controllers;

[Authorize]
public class TimetableController : Controller
{
    private readonly ITimetableService _timetableService;

    public TimetableController(ITimetableService timetableService)
    {
        _timetableService = timetableService;
    }

    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        string role = "Student";
        if (User.IsInRole("Administrator")) role = "Administrator";
        else if (User.IsInRole("Faculty")) role = "Faculty";
        else if (User.IsInRole("Student")) role = "Student";

        var items = await _timetableService.GetTimetableForUserAsync(userId, role);
        ViewBag.UserRole = role;
        return View(items);
    }
}
