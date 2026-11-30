using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class SemesterService : ISemesterService
{
    private readonly IUnitOfWork _unitOfWork;

    public SemesterService(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

    public async Task<IEnumerable<SemesterDto>> GetAllAsync()
    {
        var semesters = await _unitOfWork.Repository<Semester>().GetAllAsync();
        var enrollments = await _unitOfWork.Repository<Enrollment>().GetAllAsync();

        return semesters
            .OrderByDescending(s => s.IsActive)
            .ThenByDescending(s => s.StartDate)
            .Select(s => new SemesterDto
            {
                Id = s.Id,
                Name = s.Name,
                StartDate = s.StartDate,
                EndDate = s.EndDate,
                IsActive = s.IsActive,
                EnrollmentCount = enrollments.Count(e => e.SemesterId == s.Id)
            });
    }

    public async Task<SemesterDto?> GetByIdAsync(Guid id)
    {
        var s = await _unitOfWork.Repository<Semester>().GetByIdAsync(id);
        if (s == null) return null;
        var enrollments = await _unitOfWork.Repository<Enrollment>().FindAsync(e => e.SemesterId == id);
        return new SemesterDto
        {
            Id = s.Id,
            Name = s.Name,
            StartDate = s.StartDate,
            EndDate = s.EndDate,
            IsActive = s.IsActive,
            EnrollmentCount = enrollments.Count()
        };
    }

    public async Task CreateAsync(CreateSemesterDto dto)
    {
        var semester = new Semester
        {
            Name = dto.Name.Trim(),
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            IsActive = dto.IsActive
        };
        // If new semester is set active, deactivate others
        if (dto.IsActive)
        {
            var allSemesters = await _unitOfWork.Repository<Semester>().FindAsync(s => s.IsActive);
            foreach (var s in allSemesters)
            {
                s.IsActive = false;
                _unitOfWork.Repository<Semester>().Update(s);
            }
        }
        await _unitOfWork.Repository<Semester>().AddAsync(semester);
        await _unitOfWork.CompleteAsync();
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var semester = await _unitOfWork.Repository<Semester>().GetByIdAsync(id);
        if (semester == null) return false;
        // Don't delete if has enrollments
        var enrollments = await _unitOfWork.Repository<Enrollment>().FindAsync(e => e.SemesterId == id);
        if (enrollments.Any()) return false;
        await _unitOfWork.Repository<Semester>().SoftDeleteAsync(semester);
        return await _unitOfWork.CompleteAsync() > 0;
    }

    public async Task<bool> SetActiveAsync(Guid id)
    {
        // Deactivate all
        var allSemesters = await _unitOfWork.Repository<Semester>().GetAllAsync();
        foreach (var s in allSemesters)
        {
            s.IsActive = s.Id == id;
            _unitOfWork.Repository<Semester>().Update(s);
        }
        return await _unitOfWork.CompleteAsync() > 0;
    }
}
