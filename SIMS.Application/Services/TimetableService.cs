using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class TimetableService : ITimetableService
{
    private readonly IUnitOfWork _unitOfWork;

    public TimetableService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<TimetableItemDto>> GetTimetableForUserAsync(string userId, string role)
    {
        var courses = await _unitOfWork.Repository<Course>().GetAllAsync();
        var departments = await _unitOfWork.Repository<Department>().GetAllAsync();
        var faculties = await _unitOfWork.Repository<Faculty>().GetAllAsync();
        var users = await _unitOfWork.Repository<AppUser>().GetAllAsync();
        var students = await _unitOfWork.Repository<Student>().GetAllAsync();

        var targetCourses = new List<Course>();

        if (role == "Student")
        {
            var student = students.FirstOrDefault(s => s.UserId == userId);
            if (student != null)
            {
                var semesters = await _unitOfWork.Repository<Semester>().FindAsync(s => s.IsActive);
                var activeSemester = semesters.FirstOrDefault();
                var enrollments = activeSemester != null
                    ? await _unitOfWork.Repository<Enrollment>().FindAsync(e => e.StudentId == student.Id && e.SemesterId == activeSemester.Id)
                    : await _unitOfWork.Repository<Enrollment>().FindAsync(e => e.StudentId == student.Id);

                var enrolledCourseIds = enrollments.Select(e => e.CourseId).ToHashSet();
                targetCourses = courses.Where(c => enrolledCourseIds.Contains(c.Id)).ToList();
            }
        }
        else if (role == "Faculty")
        {
            var faculty = faculties.FirstOrDefault(f => f.UserId == userId);
            if (faculty != null)
            {
                targetCourses = courses.Where(c => c.AssignedFacultyId == faculty.Id).ToList();
            }
        }
        else
        {
            // Administrator / default: show all courses or representative courses
            targetCourses = courses.Take(15).ToList();
        }

        var days = new[] { "Thứ Hai", "Thứ Ba", "Thứ Tư", "Thứ Năm", "Thứ Sáu", "Thứ Bảy", "Chủ Nhật" };
        var slots = new[] { "Ca 1 (07:30 - 09:45)", "Ca 2 (10:00 - 12:15)", "Ca 3 (13:30 - 15:45)", "Ca 4 (16:00 - 18:15)" };
        var rooms = new[] { "Phòng A1-102", "Phòng B2-304", "Phòng C3-201", "Phòng Lab Tin Học 1", "Giảng đường lớn A" };

        var timetableItems = new List<TimetableItemDto>();

        foreach (var c in targetCourses)
        {
            // Deterministic assignment based on Course Id hashcode
            var hash = Math.Abs(c.Id.GetHashCode());
            var dayIndex = (hash % 6) + 1; // 1 to 6 (Mon - Sat)
            var slotIndex = (hash / 6) % slots.Length;
            var roomIndex = hash % rooms.Length;

            var fac = faculties.FirstOrDefault(f => f.Id == c.AssignedFacultyId);
            var facUser = users.FirstOrDefault(u => u.Id == fac?.UserId);
            var facultyName = facUser != null ? $"{facUser.FirstName} {facUser.LastName}".Trim() : "Chưa phân công";

            timetableItems.Add(new TimetableItemDto
            {
                CourseId = c.Id,
                CourseCode = c.Code,
                CourseTitle = c.Title,
                Credits = c.Credits,
                DayOfWeek = days[dayIndex - 1],
                DayIndex = dayIndex,
                TimeSlot = slots[slotIndex],
                Room = rooms[roomIndex],
                InstructorOrStudent = role == "Student" ? $"GV: {facultyName}" : $"Khoa: {departments.FirstOrDefault(d => d.Id == c.DepartmentId)?.Name ?? "N/A"}"
            });
        }

        return timetableItems.OrderBy(t => t.DayIndex).ThenBy(t => t.TimeSlot);
    }
}
