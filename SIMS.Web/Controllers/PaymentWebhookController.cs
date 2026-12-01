using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Web.Hubs;

namespace SIMS.Web.Controllers;

[ApiController]
[Route("api/payment")]
public class PaymentWebhookController : ControllerBase
{
    private readonly ITuitionService _tuitionService;
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly IConfiguration _configuration;

    public PaymentWebhookController(ITuitionService tuitionService, IHubContext<NotificationHub> hubContext, IConfiguration configuration)
    {
        _tuitionService = tuitionService;
        _hubContext = hubContext;
        _configuration = configuration;
    }

    [HttpPost("webhook")]
    public async Task<IActionResult> ReceiveWebhook([FromBody] SePayWebhookDto dto)
    {
        var expectedApiKey = _configuration["SePay:ApiKey"];
        if (!string.IsNullOrWhiteSpace(expectedApiKey))
        {
            var authHeader = Request.Headers.Authorization.ToString();
            if (!string.Equals(authHeader, $"Apikey {expectedApiKey}", StringComparison.Ordinal))
                return Unauthorized(new { success = false, message = "Invalid webhook API key" });
        }

        if (dto == null || string.IsNullOrEmpty(dto.Content))
            return BadRequest(new { success = false, message = "Invalid webhook payload" });

        if (!string.IsNullOrEmpty(dto.TransferType) &&
            !string.Equals(dto.TransferType, "in", StringComparison.OrdinalIgnoreCase))
        {
            return Ok(new { success = true });
        }

        var success = await _tuitionService.ProcessWebhookPaymentAsync(dto.Content, dto.TransferAmount);
        if (success)
        {
            await _hubContext.Clients.All.SendAsync("PaymentConfirmed", new { content = dto.Content, amount = dto.TransferAmount });
        }

        return Ok(new { success = true });
    }
}
