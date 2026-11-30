using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Interfaces;
using System.Security.Claims;

namespace SIMS.Web.Controllers;

public class HomeController : Controller
{
    private readonly IAdminPortalService _adminPortalService;
    private readonly IFacultyService _facultyService;
    private readonly IStudentPortalService _studentPortalService;
    private readonly IAnnouncementService _announcementService;

    public HomeController(
        IAdminPortalService adminPortalService,
        IFacultyService facultyService,
        IStudentPortalService studentPortalService,
        IAnnouncementService announcementService)
    {
        _adminPortalService = adminPortalService;
        _facultyService = facultyService;
        _studentPortalService = studentPortalService;
        _announcementService = announcementService;
    }

    public async Task<IActionResult> Index()
    {
        if (User.IsInRole("Administrator"))
        {
            ViewBag.Stats = await _adminPortalService.GetDashboardStatsAsync();
            ViewBag.Departments = await _adminPortalService.GetDepartmentsAsync();
            ViewBag.DashboardAnalytics = await _adminPortalService.GetDashboardAnalyticsAsync();
        }
        else if (User.IsInRole("Faculty"))
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            ViewBag.FacultyDashboard = userId is null ? null : await _facultyService.GetDashboardAsync(userId);
        }
        else if (User.IsInRole("Student"))
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            ViewBag.StudentDashboard = userId is null ? null : await _studentPortalService.GetDashboardAsync(userId);
            ViewBag.StudentGrades = userId is null ? null : await _studentPortalService.GetMyGradesAsync(userId);
        }

        // Load announcements for current user role
        if (User.Identity?.IsAuthenticated == true)
        {
            var role = User.IsInRole("Student") ? "Student" : User.IsInRole("Faculty") ? "Faculty" : null;
            ViewBag.Announcements = await _announcementService.GetAnnouncementsForRoleAsync(role);
        }

        return View();
    }

    [Microsoft.AspNetCore.Authorization.Authorize]
    public async Task<IActionResult> Announcements()
    {
        var role = User.IsInRole("Student") ? "Student" : User.IsInRole("Faculty") ? "Faculty" : null;
        var announcements = await _announcementService.GetAnnouncementsForRoleAsync(role);
        return View(announcements);
    }
}
