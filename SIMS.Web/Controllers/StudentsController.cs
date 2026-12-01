using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using System.Security.Claims;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Administrator")]
public class StudentsController : Controller
{
    private readonly IStudentService _studentService;
    private readonly UserManager<AppUser> _userManager;
    private readonly IAuditService _auditService;

    public StudentsController(IStudentService studentService, UserManager<AppUser> userManager, IAuditService auditService)
    {
        _studentService = studentService;
        _userManager = userManager;
        _auditService = auditService;
    }

    public async Task<IActionResult> Index()
    {
        var students = await _studentService.GetAllStudentsAsync();
        ViewBag.Departments = await _studentService.GetDepartmentsAsync();
        return View(students);
    }

    public async Task<IActionResult> Create()
    {
        ViewBag.Departments = new SelectList(await _studentService.GetDepartmentsAsync(), "Id", "Name");
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateStudentDto model)
    {
        if (ModelState.IsValid)
        {
            // 1. Create Identity User
            var email = $"{model.StudentId.ToLower()}@sims.com";
            var newUser = new AppUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = model.FirstName,
                LastName = model.LastName
            };

            var result = await _userManager.CreateAsync(newUser, $"{model.StudentId}@123");
            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(newUser, "Student");

                // 2. Create Student Entity
                model.UserId = newUser.Id;
                await _studentService.CreateStudentAsync(model);

                var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "admin";
                var adminName = User.Identity?.Name ?? "Admin";
                await _auditService.LogActionAsync(adminId, adminName, "Create", "Student", model.StudentId, $"Tạo sinh viên mới: {model.FirstName} {model.LastName} ({model.StudentId})");

                TempData["SuccessMessage"] = "Student created successfully!";
                return RedirectToAction(nameof(Index));
            }
            
            foreach(var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }
        }
        
        ViewBag.Departments = new SelectList(await _studentService.GetDepartmentsAsync(), "Id", "Name", model.DepartmentId);
        return View(model);
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var student = await _studentService.GetStudentByIdAsync(id);
        if (student == null) return NotFound();

        var model = new UpdateStudentDto
        {
            Id = student.Id,
            FirstName = student.FirstName,
            LastName = student.LastName,
            DateOfBirth = student.DateOfBirth,
            Address = student.Address,
            DepartmentId = student.DepartmentId
        };

        ViewBag.Departments = new SelectList(await _studentService.GetDepartmentsAsync(), "Id", "Name", model.DepartmentId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, UpdateStudentDto model)
    {
        if (id != model.Id) return NotFound();

        if (ModelState.IsValid)
        {
            await _studentService.UpdateStudentAsync(model);

            // Update AppUser names
            var student = await _studentService.GetStudentByIdAsync(id);
            if (student != null && !string.IsNullOrWhiteSpace(student.UserId))
            {
                var appUser = await _userManager.FindByIdAsync(student.UserId);
                if (appUser != null)
                {
                    appUser.FirstName = model.FirstName;
                    appUser.LastName = model.LastName;
                    await _userManager.UpdateAsync(appUser);
                }
            }

            var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "admin";
            var adminName = User.Identity?.Name ?? "Admin";
            await _auditService.LogActionAsync(adminId, adminName, "Update", "Student", model.Id.ToString(), $"Cập nhật thông tin sinh viên ID {model.Id} ({model.FirstName} {model.LastName})");

            TempData["SuccessMessage"] = "Student updated successfully!";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.Departments = new SelectList(await _studentService.GetDepartmentsAsync(), "Id", "Name", model.DepartmentId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var student = await _studentService.GetStudentByIdAsync(id);
        if (student == null) return NotFound();

        var deleted = await _studentService.DeleteStudentAsync(id);
        if (!deleted)
        {
            TempData["ErrorMessage"] = "Không thể xóa sinh viên.";
            return RedirectToAction(nameof(Index));
        }

        if (!string.IsNullOrWhiteSpace(student.UserId))
        {
            var appUser = await _userManager.FindByIdAsync(student.UserId);
            if (appUser != null)
            {
                await _userManager.DeleteAsync(appUser);
            }
        }

        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "admin";
        var adminName = User.Identity?.Name ?? "Admin";
        await _auditService.LogActionAsync(adminId, adminName, "Delete", "Student", id.ToString(), $"Xóa sinh viên ID {id} ({student.StudentId})");

        TempData["SuccessMessage"] = "Student deleted successfully!";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExportStudentsCsv()
    {
        var students = (await _studentService.GetAllStudentsAsync()).ToList();
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Mã sinh viên,Họ đệm,Tên,Email,Ngày sinh,Địa chỉ,Khoa");
        foreach (var s in students)
        {
            sb.AppendLine($"\"{s.StudentId}\",\"{s.FirstName}\",\"{s.LastName}\",\"{s.Email}\",\"{s.DateOfBirth:yyyy-MM-dd}\",\"{s.Address}\",\"{s.DepartmentName}\"");
        }

        var bytes = System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv", $"DanhSachSinhVien_{DateTime.Now:yyyyMMdd}.csv");
    }
}
