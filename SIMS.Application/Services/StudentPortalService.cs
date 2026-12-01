using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class StudentPortalService : IStudentPortalService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEmailService? _emailService;

    public StudentPortalService(IUnitOfWork unitOfWork, IEmailService? emailService = null)
    {
        _unitOfWork = unitOfWork;
        _emailService = emailService;
    }

    public async Task<Student?> GetStudentEntityByUserIdAsync(string userId)
    {
        var students = await _unitOfWork.Repository<Student>().FindAsync(s => s.UserId == userId);
        return students.FirstOrDefault();
    }

    public async Task<MyProfileDto?> GetMyProfileAsync(string userId)
    {
        var student = await GetStudentEntityByUserIdAsync(userId);
        if (student == null) return null;

        var department = await _unitOfWork.Repository<Department>().GetByIdAsync(student.DepartmentId);

        return new MyProfileDto
        {
            StudentId = student.StudentId,
            FullName = "Name is mapped in Controller",
            Email = "Email is mapped in Controller",
            DepartmentName = department?.Name ?? "N/A",
            DateOfBirth = student.DateOfBirth,
            Address = student.Address
        };
    }

    public async Task<IEnumerable<AvailableCourseDto>> GetAvailableCoursesAsync(string userId)
    {
        var student = await GetStudentEntityByUserIdAsync(userId);
        if (student == null) return new List<AvailableCourseDto>();

        // Sinh viên chỉ được đăng ký môn học thuộc khoa của mình.
        var allCourses = await _unitOfWork.Repository<Course>().FindAsync(c => c.DepartmentId == student.DepartmentId);
        var departments = await _unitOfWork.Repository<Department>().GetAllAsync();
        var faculties = await _unitOfWork.Repository<Faculty>().GetAllAsync();
        var users = await _unitOfWork.Repository<AppUser>().GetAllAsync();

        var semesters = await _unitOfWork.Repository<Semester>().FindAsync(s => s.IsActive);
        var activeSemester = semesters.FirstOrDefault();

        var enrollments = new List<Enrollment>();
        if (activeSemester != null)
        {
            var enr = await _unitOfWork.Repository<Enrollment>().FindAsync(e => e.StudentId == student.Id && e.SemesterId == activeSemester.Id);
            enrollments = enr.ToList();
        }

        return allCourses.Select(c =>
        {
            var faculty = faculties.FirstOrDefault(f => f.Id == c.AssignedFacultyId);
            var user = users.FirstOrDefault(u => u.Id == faculty?.UserId);
            var facultyName = faculty is null || user is null
                ? "Chưa phân công"
                : $"{faculty.Title} {user.FirstName} {user.LastName}".Trim();

            return new AvailableCourseDto
            {
                CourseId = c.Id,
                Code = c.Code,
                Title = c.Title,
                Credits = c.Credits,
                DepartmentName = departments.FirstOrDefault(d => d.Id == c.DepartmentId)?.Name ?? "N/A",
                FacultyName = facultyName,
                IsEnrolled = enrollments.Any(e => e.CourseId == c.Id)
            };
        }).OrderBy(c => c.Code);
    }

    public async Task<bool> EnrollInCourseAsync(string userId, Guid courseId)
    {
        if (courseId == Guid.Empty) return false;

        var student = await GetStudentEntityByUserIdAsync(userId);
        if (student == null) return false;

        // Môn học phải tồn tại và thuộc đúng khoa của sinh viên.
        var course = await _unitOfWork.Repository<Course>().GetByIdAsync(courseId);
        if (course == null || course.DepartmentId != student.DepartmentId) return false;

        var semesters = await _unitOfWork.Repository<Semester>().FindAsync(s => s.IsActive);
        var activeSemester = semesters.FirstOrDefault();
        if (activeSemester == null) return false;

        var existingEnrollment = await _unitOfWork.Repository<Enrollment>()
            .FindAsync(e => e.StudentId == student.Id && e.CourseId == courseId && e.SemesterId == activeSemester.Id);
            
        if (existingEnrollment.Any()) return false; // Already enrolled

        var enrollment = new Enrollment
        {
            StudentId = student.Id,
            CourseId = courseId,
            SemesterId = activeSemester.Id,
            EnrollmentDate = DateTime.UtcNow
        };

        await _unitOfWork.Repository<Enrollment>().AddAsync(enrollment);
        var success = await _unitOfWork.CompleteAsync() > 0;
        if (success && student?.UserId != null && _emailService != null)
        {
            var userRepo = _unitOfWork.Repository<AppUser>();
            if (userRepo != null)
            {
                var users = await userRepo.FindAsync(u => u.Id == student.UserId);
                var user = users?.FirstOrDefault();
                if (user?.Email != null)
                {
                    await _emailService.SendEmailAsync(user.Email, "Xác nhận đăng ký học phần", $"Bạn đã đăng ký thành công học phần {course?.Code} - {course?.Title}.");
                }
            }
        }
        return success;
    }

    public async Task<bool> DropCourseAsync(string userId, Guid courseId)
    {
        if (courseId == Guid.Empty) return false;

        var student = await GetStudentEntityByUserIdAsync(userId);
        if (student == null) return false;

        var semesters = await _unitOfWork.Repository<Semester>().FindAsync(s => s.IsActive);
        var activeSemester = semesters.FirstOrDefault();
        if (activeSemester == null) return false;

        var enrollments = await _unitOfWork.Repository<Enrollment>()
            .FindAsync(e => e.StudentId == student.Id && e.CourseId == courseId && e.SemesterId == activeSemester.Id);
            
        var enrollment = enrollments.FirstOrDefault();
        if (enrollment == null) return false;

        _unitOfWork.Repository<Enrollment>().Remove(enrollment);
        return await _unitOfWork.CompleteAsync() > 0;
    }

    public async Task<IEnumerable<MyGradeDto>> GetMyGradesAsync(string userId)
    {
        var student = await GetStudentEntityByUserIdAsync(userId);
        if (student == null) return new List<MyGradeDto>();

        var enrollments = await _unitOfWork.Repository<Enrollment>().FindAsync(e => e.StudentId == student.Id);
        var courses = await _unitOfWork.Repository<Course>().GetAllAsync();
        var semesters = await _unitOfWork.Repository<Semester>().GetAllAsync();

        return enrollments.Select(e => {
            var course = courses.FirstOrDefault(c => c.Id == e.CourseId);
            var sem = semesters.FirstOrDefault(s => s.Id == e.SemesterId);
            var g = e.Grade;
            string letter = "-";
            double s4 = 0.0;
            string status = "Đang học";
            int credits = course?.Credits ?? 0;

            if (g.HasValue)
            {
                var val = g.Value;
                if (val >= 8.5) { letter = "A"; s4 = 4.0; }
                else if (val >= 8.0) { letter = "B+"; s4 = 3.5; }
                else if (val >= 7.0) { letter = "B"; s4 = 3.0; }
                else if (val >= 6.5) { letter = "C+"; s4 = 2.5; }
                else if (val >= 5.5) { letter = "C"; s4 = 2.0; }
                else if (val >= 5.0) { letter = "D+"; s4 = 1.5; }
                else if (val >= 4.0) { letter = "D"; s4 = 1.0; }
                else { letter = "F"; s4 = 0.0; }

                status = val >= 4.0 ? "Đạt" : "Chưa đạt";
            }

            return new MyGradeDto
            {
                CourseCode = course?.Code ?? "N/A",
                CourseTitle = course?.Title ?? "N/A",
                Credits = credits,
                SemesterName = sem?.Name ?? "N/A",
                Grade = g,
                LetterGrade = letter,
                Scale4 = s4,
                Status = status
            };
        }).OrderBy(g => g.SemesterName);
    }

    public async Task<bool> UpdateMyProfileAsync(string userId, UpdateMyProfileDto dto)
    {
        var student = await GetStudentEntityByUserIdAsync(userId);
        if (student == null) return false;

        student.DateOfBirth = dto.DateOfBirth;
        student.Address = dto.Address.Trim();
        _unitOfWork.Repository<Student>().Update(student);
        return await _unitOfWork.CompleteAsync() > 0;
    }

    public async Task<StudentDashboardDto?> GetDashboardAsync(string userId)
    {
        var student = await GetStudentEntityByUserIdAsync(userId);
        if (student == null) return null;

        var department = await _unitOfWork.Repository<Department>().GetByIdAsync(student.DepartmentId);
        var enrollments = (await _unitOfWork.Repository<Enrollment>().FindAsync(e => e.StudentId == student.Id)).ToList();
        var courses = (await _unitOfWork.Repository<Course>().GetAllAsync()).ToList();
        var graded = enrollments.Where(e => e.Grade.HasValue).ToList();

        double? cpa4 = null;
        if (graded.Any())
        {
            double totalPoints = 0;
            int totalCredits = 0;
            foreach (var e in graded)
            {
                var c = courses.FirstOrDefault(x => x.Id == e.CourseId);
                int cr = c?.Credits ?? 3;
                double val = e.Grade!.Value;
                double s4 = 0.0;
                if (val >= 8.5) s4 = 4.0;
                else if (val >= 8.0) s4 = 3.5;
                else if (val >= 7.0) s4 = 3.0;
                else if (val >= 6.5) s4 = 2.5;
                else if (val >= 5.5) s4 = 2.0;
                else if (val >= 5.0) s4 = 1.5;
                else if (val >= 4.0) s4 = 1.0;

                totalPoints += s4 * cr;
                totalCredits += cr;
            }
            if (totalCredits > 0) cpa4 = Math.Round(totalPoints / totalCredits, 2);
        }

        string classification = "Chưa xếp loại";
        if (cpa4.HasValue)
        {
            double c = cpa4.Value;
            if (c >= 3.6) classification = "Xuất sắc";
            else if (c >= 3.2) classification = "Giỏi";
            else if (c >= 2.5) classification = "Khá";
            else if (c >= 2.0) classification = "Trung bình";
            else classification = "Yếu / Cảnh báo học vụ";
        }

        return new StudentDashboardDto
        {
            StudentId = student.StudentId,
            DepartmentName = department?.Name ?? "N/A",
            EnrolledCourseCount = enrollments.Count,
            CompletedCourseCount = graded.Count,
            EarnedCredits = graded.Where(e => e.Grade >= 4.0).Sum(e => courses.FirstOrDefault(c => c.Id == e.CourseId)?.Credits ?? 0),
            AverageGrade = graded.Count == 0 ? null : Math.Round(graded.Average(e => e.Grade!.Value), 2),
            Cpa4 = cpa4,
            AcademicClassification = classification
        };
    }
}
