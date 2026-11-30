using SIMS.Application.DTOs;

namespace SIMS.Application.Interfaces;

public interface ITuitionService
{
    Task<IEnumerable<TuitionFeeDto>> GetAllTuitionFeesAsync();
    Task<IEnumerable<TuitionFeeDto>> GetStudentTuitionFeesAsync(string userId);
    Task<TuitionFeeDto?> GetByIdAsync(Guid id);
    Task<bool> CreateTuitionFeeAsync(CreateTuitionFeeDto dto);
    Task<bool> RecordPaymentAsync(Guid id, decimal paidAmount);
    Task<bool> ProcessWebhookPaymentAsync(string content, decimal amount);
}
