using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using System.Security.Claims;

namespace SIMS.Web.Controllers;

[Authorize]
public class TuitionController : Controller
{
    private readonly ITuitionService _tuitionService;
    private readonly IStudentService _studentService;
    private readonly ISemesterService _semesterService;

    public TuitionController(ITuitionService tuitionService, IStudentService studentService, ISemesterService semesterService)
    {
        _tuitionService = tuitionService;
        _studentService = studentService;
        _semesterService = semesterService;
    }

    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Index()
    {
        var fees = await _tuitionService.GetAllTuitionFeesAsync();
        return View(fees);
    }

    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Create()
    {
        ViewBag.Students = await _studentService.GetAllStudentsAsync();
        ViewBag.Semesters = await _semesterService.GetAllAsync();
        return View();
    }

    [HttpPost]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Create(CreateTuitionFeeDto dto)
    {
        var success = await _tuitionService.CreateTuitionFeeAsync(dto);
        if (success)
        {
            TempData["SuccessMessage"] = "Đã tạo phiếu thu học phí thành công!";
            return RedirectToAction(nameof(Index));
        }
        TempData["ErrorMessage"] = "Không thể tạo phiếu thu học phí (có thể đã tồn tại cho sinh viên trong học kỳ này).";
        ViewBag.Students = await _studentService.GetAllStudentsAsync();
        ViewBag.Semesters = await _semesterService.GetAllAsync();
        return View(dto);
    }

    [HttpPost]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> RecordPayment(Guid id, decimal paidAmount)
    {
        var success = await _tuitionService.RecordPaymentAsync(id, paidAmount);
        if (success)
        {
            TempData["SuccessMessage"] = "Đã cập nhật thanh toán học phí thành công!";
        }
        else
        {
            TempData["ErrorMessage"] = "Không thể cập nhật thanh toán.";
        }
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Student")]
    public async Task<IActionResult> MyTuition()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();
        var fees = await _tuitionService.GetStudentTuitionFeesAsync(userId);
        return View(fees);
    }

    [Authorize(Roles = "Student")]
    public async Task<IActionResult> PayWithQr(Guid id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();
        var fees = await _tuitionService.GetStudentTuitionFeesAsync(userId);
        var fee = fees.FirstOrDefault(f => f.Id == id);
        if (fee == null) return NotFound();
        return View(fee);
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> CheckStatus(Guid id)
    {
        var fee = await _tuitionService.GetByIdAsync(id);
        if (fee == null) return NotFound(new { isPaid = false });
        return Json(new { isPaid = fee.IsPaid, paidAmount = fee.PaidAmount });
    }

    [Authorize(Roles = "Student")]
    [HttpPost]
    public async Task<IActionResult> ConfirmTestPayment(Guid id)
    {
        var fee = await _tuitionService.GetByIdAsync(id);
        if (fee == null) return NotFound(new { success = false });
        await _tuitionService.RecordPaymentAsync(id, fee.TotalAmount);
        return Json(new { success = true });
    }
}
