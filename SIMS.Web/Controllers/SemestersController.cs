using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Administrator")]
public class SemestersController : Controller
{
    private readonly ISemesterService _semesterService;

    public SemestersController(ISemesterService semesterService)
        => _semesterService = semesterService;

    public async Task<IActionResult> Index()
        => View(await _semesterService.GetAllAsync());

    [HttpGet]
    public IActionResult Create() => View(new CreateSemesterDto());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateSemesterDto model)
    {
        if (!ModelState.IsValid) return View(model);
        await _semesterService.CreateAsync(model);
        TempData["SuccessMessage"] = "Đã tạo học kỳ thành công!";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActive(Guid id)
    {
        await _semesterService.SetActiveAsync(id);
        TempData["SuccessMessage"] = "Đã mở đăng ký cho học kỳ này.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (!await _semesterService.DeleteAsync(id))
            TempData["ErrorMessage"] = "Không thể xóa học kỳ đang có sinh viên đăng ký.";
        else
            TempData["SuccessMessage"] = "Đã xóa học kỳ.";
        return RedirectToAction(nameof(Index));
    }
}
