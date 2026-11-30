using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using System.Security.Claims;

namespace SIMS.Web.Controllers;

[Authorize]
public class AttendanceController : Controller
{
    private readonly IAttendanceService _attendanceService;
    private readonly IFacultyService _facultyService;

    public AttendanceController(IAttendanceService attendanceService, IFacultyService facultyService)
    {
        _attendanceService = attendanceService;
        _facultyService = facultyService;
    }

    [Authorize(Roles = "Administrator,Faculty")]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var courses = await _facultyService.GetAssignedCoursesAsync(userId!);
        return View(courses);
    }

    [Authorize(Roles = "Administrator,Faculty")]
    public async Task<IActionResult> Mark(Guid courseId, DateTime? date)
    {
        var targetDate = date ?? DateTime.Today;
        ViewBag.CourseId = courseId;
        ViewBag.Date = targetDate.ToString("yyyy-MM-dd");
        var records = await _attendanceService.GetAttendancesByCourseAndDateAsync(courseId, targetDate);
        var course = await _facultyService.GetCourseByIdAsync(courseId);
        ViewBag.CourseName = course != null ? $"{course.Code} - {course.Title}" : "Lớp học phần";
        return View(records);
    }

    [HttpPost]
    [Authorize(Roles = "Administrator,Faculty")]
    public async Task<IActionResult> Mark(Guid courseId, DateTime date, List<AttendanceSaveItemDto> records)
    {
        var success = await _attendanceService.SaveAttendanceAsync(courseId, date, records);
        if (success)
        {
            TempData["SuccessMessage"] = "Đã lưu điểm danh lớp học phần thành công!";
        }
        else
        {
            TempData["ErrorMessage"] = "Không thể lưu điểm danh. Vui lòng thử lại.";
        }
        return RedirectToAction(nameof(Mark), new { courseId, date = date.ToString("yyyy-MM-dd") });
    }

    [Authorize(Roles = "Student")]
    public async Task<IActionResult> History()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();
        var history = await _attendanceService.GetStudentAttendanceHistoryAsync(userId);
        return View(history);
    }
}
