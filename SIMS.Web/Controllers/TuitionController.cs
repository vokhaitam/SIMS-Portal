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
    private readonly IAuditService _auditService;

    public TuitionController(ITuitionService tuitionService, IStudentService studentService, ISemesterService semesterService, IAuditService auditService)
    {
        _tuitionService = tuitionService;
        _studentService = studentService;
        _semesterService = semesterService;
        _auditService = auditService;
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
            var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "admin";
            var adminName = User.Identity?.Name ?? "Admin";
            await _auditService.LogActionAsync(adminId, adminName, "TuitionCreate", "TuitionFee", dto.StudentId.ToString(), $"Tạo phiếu thu học phí số tiền {dto.TotalAmount:N0} VNĐ cho sinh viên ID {dto.StudentId}");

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

    [Authorize(Roles = "Administrator")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExportTuitionCsv()
    {
        var fees = (await _tuitionService.GetAllTuitionFeesAsync()).ToList();
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Mã sinh viên,Họ và tên,Học kỳ,Tổng học phí,Đã thanh toán,Còn lại,Trạng thái");
        foreach (var f in fees)
        {
            var rem = f.TotalAmount - f.PaidAmount;
            var status = f.IsPaid ? "Đã hoàn tất" : "Còn thiếu";
            sb.AppendLine($"\"{f.StudentCode}\",\"{f.StudentName}\",\"{f.SemesterName}\",{f.TotalAmount},{f.PaidAmount},{rem},\"{status}\"");
        }

        var bytes = System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv", $"DanhSachHocPhi_{DateTime.Now:yyyyMMdd}.csv");
    }
}
