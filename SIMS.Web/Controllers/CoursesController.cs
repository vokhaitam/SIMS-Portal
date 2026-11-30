using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Administrator")]
public class CoursesController : Controller
{
    private readonly ICourseService _courseService;

    public CoursesController(ICourseService courseService)
    {
        _courseService = courseService;
    }

    public async Task<IActionResult> Index()
    {
        var courses = await _courseService.GetAllCoursesAsync();
        var departments = await _courseService.GetDepartmentsAsync();
        ViewBag.Departments = departments;
        ViewBag.FacultyOptions = await _courseService.GetFacultyOptionsAsync();
        return View(courses);
    }

    public async Task<IActionResult> Create()
    {
        await LoadFormData();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateCourseDto model)
    {
        if (ModelState.IsValid)
        {
            await _courseService.CreateCourseAsync(model);
            TempData["SuccessMessage"] = "Đã thêm môn học thành công.";
            return RedirectToAction(nameof(Index));
        }

        await LoadFormData(model.DepartmentId, model.AssignedFacultyId, model.PrerequisiteCourseId);
        return View(model);
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var course = await _courseService.GetCourseByIdAsync(id);
        if (course == null) return NotFound();

        var model = new UpdateCourseDto
        {
            Id = course.Id,
            Title = course.Title,
            Description = course.Description,
            Credits = course.Credits,
            DepartmentId = course.DepartmentId,
            AssignedFacultyId = course.AssignedFacultyId,
            PrerequisiteCourseId = course.PrerequisiteCourseId
        };

        await LoadFormData(model.DepartmentId, model.AssignedFacultyId, model.PrerequisiteCourseId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, UpdateCourseDto model)
    {
        if (id != model.Id) return NotFound();

        if (ModelState.IsValid)
        {
            await _courseService.UpdateCourseAsync(model);
            TempData["SuccessMessage"] = "Đã cập nhật môn học thành công.";
            return RedirectToAction(nameof(Index));
        }

        await LoadFormData(model.DepartmentId, model.AssignedFacultyId, model.PrerequisiteCourseId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (await _courseService.DeleteCourseAsync(id))
        {
            TempData["SuccessMessage"] = "Đã xóa môn học thành công.";
        }
        else
        {
            TempData["ErrorMessage"] = "Không thể xóa môn học. Môn học không tồn tại hoặc đã bị xóa.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignFaculty(Guid courseId, Guid facultyId)
    {
        if (await _courseService.AssignFacultyToCourseAsync(courseId, facultyId))
        {
            TempData["SuccessMessage"] = "Đã phân công giảng viên phụ trách môn học.";
        }
        else
        {
            TempData["ErrorMessage"] = "Không thể phân công giảng viên.";
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadFormData(Guid? departmentId = null, Guid? facultyId = null, Guid? prerequisiteId = null)
    {
        ViewBag.Departments = new SelectList(await _courseService.GetDepartmentsAsync(), "Id", "Name", departmentId);
        ViewBag.Faculties = new SelectList(await _courseService.GetFacultyOptionsAsync(), "Id", "DisplayName", facultyId);
        var courses = (await _courseService.GetAllCoursesAsync()).ToList();
        ViewBag.Prerequisites = new SelectList(courses, "Id", "Title", prerequisiteId);
    }
}
