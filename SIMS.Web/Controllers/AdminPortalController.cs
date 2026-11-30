using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Administrator")]
public class AdminPortalController : Controller
{
    private readonly IAdminPortalService _adminPortalService;
    private readonly UserManager<AppUser> _userManager;

    public AdminPortalController(IAdminPortalService adminPortalService, UserManager<AppUser> userManager)
    {
        _adminPortalService = adminPortalService;
        _userManager = userManager;
    }

    public async Task<IActionResult> Departments()
    {
        return View(await _adminPortalService.GetDepartmentsAsync());
    }

    public async Task<IActionResult> CreateDepartment()
    {
        return View(new CreateDepartmentDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateDepartment(CreateDepartmentDto model)
    {
        if (ModelState.IsValid && await _adminPortalService.CreateDepartmentAsync(model))
        {
            TempData["SuccessMessage"] = "Đã thêm khoa thành công.";
            return RedirectToAction(nameof(Departments));
        }

        if (ModelState.IsValid) ModelState.AddModelError(string.Empty, "Mã khoa đã tồn tại.");
        return View(model);
    }

    public async Task<IActionResult> EditDepartment(Guid id)
    {
        var department = await _adminPortalService.GetDepartmentByIdAsync(id);
        if (department == null) return NotFound();

        return View(new UpdateDepartmentDto
        {
            Id = department.Id,
            Code = department.Code,
            Name = department.Name,
            Description = department.Description
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditDepartment(UpdateDepartmentDto model)
    {
        if (ModelState.IsValid && await _adminPortalService.UpdateDepartmentAsync(model))
        {
            TempData["SuccessMessage"] = "Đã cập nhật khoa thành công.";
            return RedirectToAction(nameof(Departments));
        }

        if (ModelState.IsValid) ModelState.AddModelError(string.Empty, "Mã khoa đã tồn tại.");
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteDepartment(Guid id)
    {
        if (await _adminPortalService.DeleteDepartmentAsync(id))
        {
            TempData["SuccessMessage"] = "Đã xóa khoa thành công.";
        }
        else
        {
            TempData["ErrorMessage"] = "Không thể xóa khoa vì khoa đang có sinh viên, giảng viên hoặc môn học.";
        }
        return RedirectToAction(nameof(Departments));
    }

    public async Task<IActionResult> Faculties()
    {
        return View(await _adminPortalService.GetFacultiesAsync());
    }

    public async Task<IActionResult> CreateFaculty()
    {
        await LoadDepartments();
        return View(new CreateFacultyDto { HireDate = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateFaculty(CreateFacultyDto model)
    {
        if (ModelState.IsValid)
        {
            var user = new AppUser
            {
                UserName = model.Email.Trim(),
                Email = model.Email.Trim(),
                EmailConfirmed = true,
                FirstName = model.FirstName.Trim(),
                LastName = model.LastName.Trim()
            };
            var result = await _userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            }
            else
            {
                await _userManager.AddToRoleAsync(user, "Faculty");
                await _adminPortalService.CreateFacultyAsync(new CreateFacultyDto
                {
                    FacultyId = model.FacultyId,
                    FirstName = model.FirstName,
                    LastName = model.LastName,
                    Email = model.Email,
                    Title = model.Title,
                    DepartmentId = model.DepartmentId,
                    HireDate = model.HireDate,
                    Password = model.Password
                });
                TempData["SuccessMessage"] = "Đã thêm giảng viên thành công.";
                return RedirectToAction(nameof(Faculties));
            }
        }

        await LoadDepartments();
        return View(model);
    }

    public async Task<IActionResult> EditFaculty(Guid id)
    {
        var faculty = await _adminPortalService.GetFacultyByIdAsync(id);
        if (faculty == null) return NotFound();

        var user = await _userManager.FindByIdAsync(faculty.UserId);
        await LoadDepartments();
        return View(new UpdateFacultyDto
        {
            Id = faculty.Id,
            FirstName = user?.FirstName ?? string.Empty,
            LastName = user?.LastName ?? string.Empty,
            Email = user?.Email ?? string.Empty,
            Title = faculty.Title,
            DepartmentId = faculty.DepartmentId,
            HireDate = faculty.HireDate
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditFaculty(UpdateFacultyDto model)
    {
        if (ModelState.IsValid)
        {
            var faculty = await _adminPortalService.GetFacultyByIdAsync(model.Id);
            if (faculty == null) return NotFound();

            var user = await _userManager.FindByIdAsync(faculty.UserId);
            if (user != null)
            {
                user.FirstName = model.FirstName.Trim();
                user.LastName = model.LastName.Trim();
                user.Email = model.Email.Trim();
                user.NormalizedEmail = _userManager.NormalizeEmail(model.Email);
                user.UserName = model.Email.Trim();
                user.NormalizedUserName = _userManager.NormalizeName(model.Email);
                var result = await _userManager.UpdateAsync(user);
                if (!result.Succeeded)
                {
                    foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            if (ModelState.IsValid && await _adminPortalService.UpdateFacultyAsync(model))
            {
                TempData["SuccessMessage"] = "Đã cập nhật giảng viên thành công.";
                return RedirectToAction(nameof(Faculties));
            }
        }

        await LoadDepartments();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteFaculty(Guid id)
    {
        var faculty = await _adminPortalService.GetFacultyByIdAsync(id);
        if (faculty == null) return NotFound();

        if (!await _adminPortalService.DeleteFacultyAsync(id))
        {
            TempData["ErrorMessage"] = "Không thể xóa giảng viên vì đang phụ trách môn học.";
            return RedirectToAction(nameof(Faculties));
        }

        var user = await _userManager.FindByIdAsync(faculty.UserId);
        if (user != null) await _userManager.DeleteAsync(user);
        TempData["SuccessMessage"] = "Đã xóa giảng viên thành công.";
        return RedirectToAction(nameof(Faculties));
    }

    private async Task LoadDepartments()
    {
        ViewBag.Departments = new SelectList(await _adminPortalService.GetDepartmentsAsync(), "Id", "Name");
    }
}
