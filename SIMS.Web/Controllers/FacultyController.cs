using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;
using System.Security.Claims;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Faculty,Administrator")]
public class FacultyController : Controller
{
    private readonly IFacultyService _facultyService;
    private readonly IUnitOfWork _unitOfWork;

    public FacultyController(IFacultyService facultyService, IUnitOfWork unitOfWork)
    {
        _facultyService = facultyService;
        _unitOfWork = unitOfWork;
    }

    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var courses = (await _facultyService.GetAssignedCoursesAsync(userId)).ToList();
        var departments = (await _unitOfWork.Repository<Department>().GetAllAsync()).ToList();
        var enrollments = await _unitOfWork.Repository<Enrollment>().GetAllAsync();
        var students = await _unitOfWork.Repository<Student>().GetAllAsync();
        var users = await _unitOfWork.Repository<AppUser>().GetAllAsync();

        ViewBag.Departments = departments;
        ViewBag.CourseRows = courses.Select(c =>
        {
            var classEnrollments = enrollments.Where(e => e.CourseId == c.Id).ToList();
            var studentNames = classEnrollments
                .Select(e => students.FirstOrDefault(s => s.Id == e.StudentId))
                .Where(s => s is not null)
                .Select(s =>
                {
                    var user = users.FirstOrDefault(u => u.Id == s!.UserId);
                    return user is null ? s!.StudentId : $"{user.FirstName} {user.LastName} ({s!.StudentId})";
                })
                .ToList();

            return new TeachingClassRowDto
            {
                CourseId = c.Id,
                CourseCode = c.Code,
                CourseTitle = c.Title,
                Credits = c.Credits,
                DepartmentName = departments.FirstOrDefault(d => d.Id == c.DepartmentId)?.Name ?? "N/A",
                StudentCount = classEnrollments.Count,
                StudentNames = studentNames
            };
        }).ToList();
        return View();
    }

    public async Task<IActionResult> CourseGrades(Guid id)
    {
        var course = await _facultyService.GetCourseByIdAsync(id);
        if (course == null) return NotFound();

        var grades = (await _facultyService.GetCourseGradesAsync(id)).ToList();
        var students = await _unitOfWork.Repository<Student>().GetAllAsync();
        var users = await _unitOfWork.Repository<AppUser>().GetAllAsync();

        ViewBag.CourseTitle = course.Title;
        ViewBag.CourseCode = course.Code;
        ViewBag.CourseId = course.Id;
        ViewBag.GradeRows = grades.Select(g =>
        {
            var student = students.FirstOrDefault(s => s.Id == g.StudentId);
            var user = users.FirstOrDefault(u => u.Id == student?.UserId);
            return new CourseGradeRowDto
            {
                EnrollmentId = g.EnrollmentId,
                StudentId = g.StudentId,
                StudentCode = g.StudentCode,
                StudentName = user is null ? g.StudentName : $"{user.FirstName} {user.LastName}",
                Grade = g.Grade
            };
        }).ToList();

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveGrades(Guid courseId, List<CourseGradeUpdateDto> updates)
    {
        if (ModelState.IsValid)
        {
            await _facultyService.UpdateGradesAsync(updates);
            TempData["SuccessMessage"] = "Đã lưu bảng điểm thành công.";
        }
        else
        {
            TempData["ErrorMessage"] = "Không thể lưu điểm. Vui lòng kiểm tra lại dữ liệu.";
        }

        return RedirectToAction(nameof(CourseGrades), new { id = courseId });
    }
}
