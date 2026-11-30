using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using System.Security.Claims;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Student")]
public class StudentPortalController : Controller
{
    private readonly IStudentPortalService _studentPortalService;
    private readonly UserManager<AppUser> _userManager;
    private readonly IWebHostEnvironment _webHostEnvironment;

    public StudentPortalController(IStudentPortalService studentPortalService, UserManager<AppUser> userManager, IWebHostEnvironment webHostEnvironment)
    {
        _studentPortalService = studentPortalService;
        _userManager = userManager;
        _webHostEnvironment = webHostEnvironment;
    }

    private string GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    public async Task<IActionResult> Profile()
    {
        var profile = await _studentPortalService.GetMyProfileAsync(GetUserId());
        if (profile == null) return NotFound("Student profile not found.");

        var appUser = await _userManager.FindByIdAsync(GetUserId());
        if (appUser != null)
        {
            profile.FullName = $"{appUser.FirstName} {appUser.LastName}";
            profile.Email = appUser.Email ?? "";
            profile.ProfileImageUrl = appUser.ProfileImageUrl;
        }

        return View(profile);
    }

    [HttpGet]
    public async Task<IActionResult> EditProfile()
    {
        var profile = await _studentPortalService.GetMyProfileAsync(GetUserId());
        if (profile == null) return NotFound("Student profile not found.");

        var appUser = await _userManager.FindByIdAsync(GetUserId());
        return View(new UpdateMyProfileDto
        {
            FirstName = appUser?.FirstName ?? string.Empty,
            LastName = appUser?.LastName ?? string.Empty,
            Email = appUser?.Email ?? string.Empty,
            DateOfBirth = profile.DateOfBirth,
            Address = profile.Address
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditProfile(UpdateMyProfileDto model, IFormFile? profileImage)
    {
        if (!ModelState.IsValid) return View(model);

        var appUser = await _userManager.FindByIdAsync(GetUserId());
        if (appUser == null) return NotFound();

        appUser.FirstName = model.FirstName.Trim();
        appUser.LastName = model.LastName.Trim();
        if (!string.Equals(appUser.Email, model.Email, StringComparison.OrdinalIgnoreCase))
        {
            appUser.Email = model.Email.Trim();
            appUser.NormalizedEmail = _userManager.NormalizeEmail(model.Email);
            appUser.UserName = model.Email.Trim();
            appUser.NormalizedUserName = _userManager.NormalizeName(model.Email);
        }

        // Handle profile image upload
        if (profileImage != null && profileImage.Length > 0)
        {
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
            var ext = Path.GetExtension(profileImage.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(ext))
            {
                ModelState.AddModelError("ProfileImage", "Chỉ chấp nhận file ảnh (.jpg, .jpeg, .png, .gif, .webp).");
                return View(model);
            }
            if (profileImage.Length > 5 * 1024 * 1024)
            {
                ModelState.AddModelError("ProfileImage", "Ảnh không được vượt quá 5MB.");
                return View(model);
            }

            var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "avatars");
            Directory.CreateDirectory(uploadsFolder);

            // Delete old image if exists
            if (!string.IsNullOrEmpty(appUser.ProfileImageUrl))
            {
                var oldPath = Path.Combine(_webHostEnvironment.WebRootPath, appUser.ProfileImageUrl.TrimStart('/'));
                if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
            }

            var fileName = $"{GetUserId()}{ext}";
            var filePath = Path.Combine(uploadsFolder, fileName);
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await profileImage.CopyToAsync(stream);
            }
            appUser.ProfileImageUrl = $"/uploads/avatars/{fileName}";
        }

        var result = await _userManager.UpdateAsync(appUser);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        if (await _studentPortalService.UpdateMyProfileAsync(GetUserId(), model))
        {
            TempData["SuccessMessage"] = "Hồ sơ cá nhân đã được cập nhật.";
            return RedirectToAction(nameof(Profile));
        }

        TempData["ErrorMessage"] = "Không thể cập nhật hồ sơ.";
        return RedirectToAction(nameof(Profile));
    }

    public async Task<IActionResult> Registration()
    {
        var courses = await _studentPortalService.GetAvailableCoursesAsync(GetUserId());
        return View(courses);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Enroll(Guid courseId)
    {
        var success = await _studentPortalService.EnrollInCourseAsync(GetUserId(), courseId);
        if (success) TempData["SuccessMessage"] = "Đăng ký học phần thành công!";
        else TempData["ErrorMessage"] = "Đăng ký thất bại. Môn học không tồn tại, không thuộc khoa của bạn hoặc bạn đã đăng ký môn này rồi.";
        
        return RedirectToAction(nameof(Registration));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Drop(Guid courseId)
    {
        var success = await _studentPortalService.DropCourseAsync(GetUserId(), courseId);
        if (success) TempData["SuccessMessage"] = "Hủy đăng ký học phần thành công!";
        else TempData["ErrorMessage"] = "Hủy thất bại. Không tìm thấy thông tin đăng ký.";
        
        return RedirectToAction(nameof(Registration));
    }

    public async Task<IActionResult> MyGrades()
    {
        var grades = await _studentPortalService.GetMyGradesAsync(GetUserId());
        return View(grades);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExportGradesCsv()
    {
        var grades = (await _studentPortalService.GetMyGradesAsync(GetUserId())).ToList();
        var appUser = await _userManager.FindByIdAsync(GetUserId());
        var studentName = appUser != null ? $"{appUser.FirstName}_{appUser.LastName}" : "Student";

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Học kỳ,Mã môn,Tên học phần,Tín chỉ,Điểm số,Điểm chữ,Trạng thái");
        foreach (var g in grades)
        {
            var letter = g.Grade.HasValue ? (g.Grade >= 8.5 ? "A" : g.Grade >= 7 ? "B" : g.Grade >= 5 ? "C" : "D") : "-";
            var status = !g.Grade.HasValue ? "Đang học" : (g.Grade >= 5 ? "Đạt" : "Chưa đạt");
            sb.AppendLine($"\"{g.SemesterName}\",\"{g.CourseCode}\",\"{g.CourseTitle}\",{g.Credits},{g.Grade?.ToString("0.0") ?? "-"},{letter},{status}");
        }

        var bytes = System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv", $"BangDiem_{studentName}.csv");
    }
}
