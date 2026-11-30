using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Web.Hubs;
using System.Security.Claims;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Administrator")]
public class AnnouncementsController : Controller
{
    private readonly IAnnouncementService _announcementService;
    private readonly IHubContext<NotificationHub> _hubContext;

    public AnnouncementsController(IAnnouncementService announcementService, IHubContext<NotificationHub> hubContext)
    {
        _announcementService = announcementService;
        _hubContext = hubContext;
    }

    private string GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    public async Task<IActionResult> Index()
        => View(await _announcementService.GetAllAnnouncementsAsync());

    [HttpGet]
    public IActionResult Create() => View(new CreateAnnouncementDto());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateAnnouncementDto model)
    {
        if (!ModelState.IsValid) return View(model);
        await _announcementService.CreateAsync(model, GetUserId());

        await _hubContext.Clients.All.SendAsync("ReceiveAnnouncement", new { title = model.Title, content = model.Content });

        TempData["SuccessMessage"] = "Đã tạo thông báo thành công!";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _announcementService.DeleteAsync(id);
        TempData["SuccessMessage"] = "Đã xóa thông báo.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> TogglePin(Guid id)
    {
        await _announcementService.TogglePinAsync(id);
        return RedirectToAction(nameof(Index));
    }
}
