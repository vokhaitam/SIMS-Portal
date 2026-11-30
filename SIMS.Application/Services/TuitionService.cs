using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class TuitionService : ITuitionService
{
    private readonly IUnitOfWork _unitOfWork;

    public TuitionService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<TuitionFeeDto>> GetAllTuitionFeesAsync()
    {
        var fees = (await _unitOfWork.Repository<TuitionFee>().GetAllAsync()).ToList();
        var students = (await _unitOfWork.Repository<Student>().GetAllAsync()).ToList();
        var users = (await _unitOfWork.Repository<AppUser>().GetAllAsync()).ToList();
        var semesters = (await _unitOfWork.Repository<Semester>().GetAllAsync()).ToList();

        var result = new List<TuitionFeeDto>();
        foreach (var fee in fees)
        {
            var student = students.FirstOrDefault(s => s.Id == fee.StudentId);
            var user = student != null ? users.FirstOrDefault(u => u.Id == student.UserId) : null;
            var semester = semesters.FirstOrDefault(s => s.Id == fee.SemesterId);

            result.Add(new TuitionFeeDto
            {
                Id = fee.Id,
                StudentId = fee.StudentId,
                StudentCode = student?.StudentId ?? "N/A",
                StudentName = user != null ? $"{user.FirstName} {user.LastName}".Trim() : (student?.StudentId ?? "N/A"),
                SemesterId = fee.SemesterId,
                SemesterName = semester?.Name ?? "N/A",
                TotalAmount = fee.TotalAmount,
                PaidAmount = fee.PaidAmount,
                IsPaid = fee.IsPaid,
                PaymentDate = fee.PaymentDate
            });
        }
        return result;
    }

    public async Task<IEnumerable<TuitionFeeDto>> GetStudentTuitionFeesAsync(string userId)
    {
        var students = await _unitOfWork.Repository<Student>().FindAsync(s => s.UserId == userId);
        var student = students.FirstOrDefault();
        if (student == null) return new List<TuitionFeeDto>();

        var fees = await _unitOfWork.Repository<TuitionFee>().FindAsync(t => t.StudentId == student.Id);
        var users = (await _unitOfWork.Repository<AppUser>().GetAllAsync()).ToList();
        var semesters = (await _unitOfWork.Repository<Semester>().GetAllAsync()).ToList();
        var user = users.FirstOrDefault(u => u.Id == student.UserId);

        var result = new List<TuitionFeeDto>();
        foreach (var fee in fees)
        {
            var semester = semesters.FirstOrDefault(s => s.Id == fee.SemesterId);
            result.Add(new TuitionFeeDto
            {
                Id = fee.Id,
                StudentId = fee.StudentId,
                StudentCode = student.StudentId,
                StudentName = user != null ? $"{user.FirstName} {user.LastName}".Trim() : student.StudentId,
                SemesterId = fee.SemesterId,
                SemesterName = semester?.Name ?? "N/A",
                TotalAmount = fee.TotalAmount,
                PaidAmount = fee.PaidAmount,
                IsPaid = fee.IsPaid,
                PaymentDate = fee.PaymentDate
            });
        }
        return result;
    }

    public async Task<TuitionFeeDto?> GetByIdAsync(Guid id)
    {
        var fees = await GetAllTuitionFeesAsync();
        return fees.FirstOrDefault(f => f.Id == id);
    }

    public async Task<bool> CreateTuitionFeeAsync(CreateTuitionFeeDto dto)
    {
        var existing = await _unitOfWork.Repository<TuitionFee>()
            .FindAsync(t => t.StudentId == dto.StudentId && t.SemesterId == dto.SemesterId);
        if (existing.Any()) return false;

        var fee = new TuitionFee
        {
            StudentId = dto.StudentId,
            SemesterId = dto.SemesterId,
            TotalAmount = dto.TotalAmount,
            PaidAmount = 0,
            IsPaid = false
        };

        await _unitOfWork.Repository<TuitionFee>().AddAsync(fee);
        return await _unitOfWork.CompleteAsync() > 0;
    }

    public async Task<bool> RecordPaymentAsync(Guid id, decimal paidAmount)
    {
        var fee = await _unitOfWork.Repository<TuitionFee>().GetByIdAsync(id);
        if (fee == null) return false;

        fee.PaidAmount = paidAmount;
        fee.IsPaid = fee.PaidAmount >= fee.TotalAmount;
        fee.PaymentDate = fee.IsPaid ? DateTime.UtcNow : null;

        _unitOfWork.Repository<TuitionFee>().Update(fee);
        return await _unitOfWork.CompleteAsync() > 0;
    }

    public async Task<bool> ProcessWebhookPaymentAsync(string content, decimal amount)
    {
        var contentUpper = content.ToUpperInvariant();
        var allFees = (await _unitOfWork.Repository<TuitionFee>().GetAllAsync()).Where(f => !f.IsPaid).ToList();
        var students = (await _unitOfWork.Repository<Student>().GetAllAsync()).ToList();

        foreach (var fee in allFees)
        {
            var student = students.FirstOrDefault(s => s.Id == fee.StudentId);
            if (student != null && contentUpper.Contains(student.StudentId.ToUpperInvariant()))
            {
                if (amount >= (fee.TotalAmount - fee.PaidAmount))
                {
                    fee.PaidAmount = fee.TotalAmount;
                    fee.IsPaid = true;
                    fee.PaymentDate = DateTime.UtcNow;
                    _unitOfWork.Repository<TuitionFee>().Update(fee);
                    return await _unitOfWork.CompleteAsync() > 0;
                }
            }
        }
        return false;
    }
}
