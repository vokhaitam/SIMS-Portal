using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using System.Security.Claims;

namespace SIMS.Web.Controllers;

[Authorize]
public class GradeAppealsController : Controller
{
    private readonly IGradeAppealService _gradeAppealService;

    public GradeAppealsController(IGradeAppealService gradeAppealService)
    {
        _gradeAppealService = gradeAppealService;
    }

    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        if (User.IsInRole("Student"))
        {
            var appeals = await _gradeAppealService.GetAppealsByStudentAsync(userId);
            return View("StudentIndex", appeals);
        }
        else if (User.IsInRole("Faculty"))
        {
            var appeals = await _gradeAppealService.GetAppealsByFacultyAsync(userId);
            return View("FacultyIndex", appeals);
        }
        else if (User.IsInRole("Administrator"))
        {
            var appeals = await _gradeAppealService.GetAllAppealsAsync();
            return View("AdminIndex", appeals);
        }

        return Forbid();
    }

    [Authorize(Roles = "Student")]
    public async Task<IActionResult> Create()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        ViewBag.EnrolledCourses = await _gradeAppealService.GetEnrolledCoursesForStudentAsync(userId);
        return View();
    }

    [HttpPost]
    [Authorize(Roles = "Student")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateGradeAppealDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        if (ModelState.IsValid)
        {
            var success = await _gradeAppealService.CreateAppealAsync(dto, userId);
            if (success)
            {
                TempData["SuccessMessage"] = "Gửi đơn phúc khảo điểm thành công!";
                return RedirectToAction(nameof(Index));
            }
            TempData["ErrorMessage"] = "Không thể gửi đơn phúc khảo (có thể đã gửi cho môn này hoặc chưa đăng ký môn học).";
        }

        ViewBag.EnrolledCourses = await _gradeAppealService.GetEnrolledCoursesForStudentAsync(userId);
        return View(dto);
    }

    [HttpPost]
    [Authorize(Roles = "Faculty,Administrator")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Resolve(ResolveGradeAppealDto dto)
    {
        if (ModelState.IsValid)
        {
            var success = await _gradeAppealService.ResolveAppealAsync(dto);
            if (success)
            {
                TempData["SuccessMessage"] = "Đã xử lý đơn phúc khảo thành công!";
            }
            else
            {
                TempData["ErrorMessage"] = "Không thể xử lý đơn phúc khảo.";
            }
        }
        return RedirectToAction(nameof(Index));
    }
}
