using FluentAssertions;
using Moq;
using SIMS.Application.DTOs;
using SIMS.Application.Services;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;
using System.Linq.Expressions;

namespace SIMS.Tests;

public class ServiceUnitTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();

    private static Mock<IGenericRepository<T>> CreateRepoMock<T>(IEnumerable<T>? data = null) where T : class
    {
        var list = (data ?? Enumerable.Empty<T>()).ToList();
        var repo = new Mock<IGenericRepository<T>>();
        repo.Setup(r => r.GetAllAsync()).ReturnsAsync(list);
        repo.Setup(r => r.FindAsync(It.IsAny<Expression<Func<T, bool>>>()))
            .ReturnsAsync((Expression<Func<T, bool>> expr) => list.Where(expr.Compile()).ToList());
        return repo;
    }

    // 1. StudentService
    [Fact]
    public async Task StudentService_GetAllStudentsAsync_ShouldMapDepartmentAndUser()
    {
        var deptId = Guid.NewGuid();
        var userId = "user-1";
        var students = new[] { new Student { Id = Guid.NewGuid(), StudentId = "SE12345", UserId = userId, DepartmentId = deptId } };
        var depts = new[] { new Department { Id = deptId, Code = "SE", Name = "Software Engineering" } };
        var users = new[] { new AppUser { Id = userId, FirstName = "Jane", LastName = "Smith", Email = "jane@sims.com" } };

        _unitOfWorkMock.Setup(u => u.Repository<Student>()).Returns(CreateRepoMock(students).Object);
        _unitOfWorkMock.Setup(u => u.Repository<Department>()).Returns(CreateRepoMock(depts).Object);
        _unitOfWorkMock.Setup(u => u.Repository<AppUser>()).Returns(CreateRepoMock(users).Object);

        var sut = new StudentService(_unitOfWorkMock.Object);
        var result = (await sut.GetAllStudentsAsync()).ToList();

        result.Should().HaveCount(1);
        result[0].DepartmentName.Should().Be("Software Engineering");
        result[0].Email.Should().Be("jane@sims.com");
    }

    [Fact]
    public async Task StudentService_CreateStudentAsync_ShouldAddAndSave()
    {
        var repo = CreateRepoMock<Student>();
        _unitOfWorkMock.Setup(u => u.Repository<Student>()).Returns(repo.Object);
        _unitOfWorkMock.Setup(u => u.CompleteAsync()).ReturnsAsync(1);

        var sut = new StudentService(_unitOfWorkMock.Object);
        var ok = await sut.CreateStudentAsync(new CreateStudentDto
        {
            StudentId = "SE99999",
            UserId = "u99",
            DepartmentId = Guid.NewGuid(),
            DateOfBirth = new DateTime(2003, 1, 1),
            Address = "Hanoi"
        });

        ok.Should().BeTrue();
        repo.Verify(r => r.AddAsync(It.Is<Student>(s => s.StudentId == "SE99999")), Times.Once);
    }

    [Fact]
    public async Task StudentService_UpdateStudentAsync_ShouldReturnFalseWhenNotFound()
    {
        var repo = CreateRepoMock<Student>();
        repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Student?)null);
        _unitOfWorkMock.Setup(u => u.Repository<Student>()).Returns(repo.Object);

        var sut = new StudentService(_unitOfWorkMock.Object);
        var ok = await sut.UpdateStudentAsync(new UpdateStudentDto { Id = Guid.NewGuid() });

        ok.Should().BeFalse();
    }

    // 2. CourseService
    [Fact]
    public async Task CourseService_GetAllCoursesAsync_ShouldMapUnassignedFacultyStatus()
    {
        var deptId = Guid.NewGuid();
        var courses = new[] { new Course { Id = Guid.NewGuid(), Code = "PRN211", Title = ".NET", Credits = 3, DepartmentId = deptId, AssignedFacultyId = null } };
        var depts = new[] { new Department { Id = deptId, Name = "Software Engineering" } };

        _unitOfWorkMock.Setup(u => u.Repository<Course>()).Returns(CreateRepoMock(courses).Object);
        _unitOfWorkMock.Setup(u => u.Repository<Department>()).Returns(CreateRepoMock(depts).Object);
        _unitOfWorkMock.Setup(u => u.Repository<Faculty>()).Returns(CreateRepoMock<Faculty>().Object);
        _unitOfWorkMock.Setup(u => u.Repository<AppUser>()).Returns(CreateRepoMock<AppUser>().Object);
        _unitOfWorkMock.Setup(u => u.Repository<Enrollment>()).Returns(CreateRepoMock<Enrollment>().Object);

        var sut = new CourseService(_unitOfWorkMock.Object);
        var result = (await sut.GetAllCoursesAsync()).ToList();

        result.Should().HaveCount(1);
        result[0].AssignedFacultyName.Should().Be("Chưa phân công");
    }

    [Fact]
    public async Task CourseService_AssignFacultyToCourseAsync_ShouldReturnFalseWhenFacultyMissing()
    {
        var courseId = Guid.NewGuid();
        var courseRepo = CreateRepoMock<Course>();
        courseRepo.Setup(r => r.GetByIdAsync(courseId)).ReturnsAsync(new Course { Id = courseId });
        var facultyRepo = CreateRepoMock<Faculty>();
        facultyRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Faculty?)null);

        _unitOfWorkMock.Setup(u => u.Repository<Course>()).Returns(courseRepo.Object);
        _unitOfWorkMock.Setup(u => u.Repository<Faculty>()).Returns(facultyRepo.Object);

        var sut = new CourseService(_unitOfWorkMock.Object);
        var ok = await sut.AssignFacultyToCourseAsync(courseId, Guid.NewGuid());

        ok.Should().BeFalse();
    }

    // 3. FacultyService
    [Fact]
    public async Task FacultyService_GetAssignedCoursesAsync_ShouldFilterByUser()
    {
        var facultyId = Guid.NewGuid();
        var faculties = new[] { new Faculty { Id = facultyId, UserId = "fac-1", FacultyId = "F01" } };
        var courses = new[]
        {
            new Course { Code = "PRN211", AssignedFacultyId = facultyId },
            new Course { Code = "MKT101", AssignedFacultyId = Guid.NewGuid() }
        };

        _unitOfWorkMock.Setup(u => u.Repository<Faculty>()).Returns(CreateRepoMock(faculties).Object);
        _unitOfWorkMock.Setup(u => u.Repository<Course>()).Returns(CreateRepoMock(courses).Object);

        var sut = new FacultyService(_unitOfWorkMock.Object);
        var result = (await sut.GetAssignedCoursesAsync("fac-1")).ToList();

        result.Should().ContainSingle(c => c.Code == "PRN211");
    }

    [Fact]
    public async Task FacultyService_UpdateGradesAsync_ShouldUpdateOnlyExistingEnrollments()
    {
        var existingId = Guid.NewGuid();
        var enrollment = new Enrollment { Id = existingId, Grade = null };
        var repo = CreateRepoMock<Enrollment>();
        repo.Setup(r => r.GetByIdAsync(existingId)).ReturnsAsync(enrollment);
        repo.Setup(r => r.GetByIdAsync(It.Is<Guid>(g => g != existingId))).ReturnsAsync((Enrollment?)null);

        _unitOfWorkMock.Setup(u => u.Repository<Enrollment>()).Returns(repo.Object);
        _unitOfWorkMock.Setup(u => u.CompleteAsync()).ReturnsAsync(1);

        var sut = new FacultyService(_unitOfWorkMock.Object);
        await sut.UpdateGradesAsync(new[]
        {
            new CourseGradeUpdateDto { EnrollmentId = existingId, Grade = 8.5 },
            new CourseGradeUpdateDto { EnrollmentId = Guid.NewGuid(), Grade = 9.0 }
        });

        enrollment.Grade.Should().Be(8.5);
        repo.Verify(r => r.Update(enrollment), Times.Once);
    }

    // 4. StudentPortalService
    [Fact]
    public async Task StudentPortalService_EnrollInCourseAsync_ShouldRejectDuplicateEnrollment()
    {
        var deptId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var semId = Guid.NewGuid();

        var students = new[] { new Student { Id = studentId, UserId = "stu-1", DepartmentId = deptId } };
        var courseRepo = CreateRepoMock<Course>();
        courseRepo.Setup(r => r.GetByIdAsync(courseId)).ReturnsAsync(new Course { Id = courseId, DepartmentId = deptId });
        var semesters = new[] { new Semester { Id = semId, IsActive = true } };
        var enrollments = new[] { new Enrollment { StudentId = studentId, CourseId = courseId, SemesterId = semId } };

        _unitOfWorkMock.Setup(u => u.Repository<Student>()).Returns(CreateRepoMock(students).Object);
        _unitOfWorkMock.Setup(u => u.Repository<Course>()).Returns(courseRepo.Object);
        _unitOfWorkMock.Setup(u => u.Repository<Semester>()).Returns(CreateRepoMock(semesters).Object);
        _unitOfWorkMock.Setup(u => u.Repository<Enrollment>()).Returns(CreateRepoMock(enrollments).Object);

        var sut = new StudentPortalService(_unitOfWorkMock.Object);
        var ok = await sut.EnrollInCourseAsync("stu-1", courseId);

        ok.Should().BeFalse();
    }

    [Fact]
    public async Task StudentPortalService_EnrollInCourseAsync_ShouldRejectDifferentDepartmentCourse()
    {
        var student = new Student { Id = Guid.NewGuid(), UserId = "stu-1", DepartmentId = Guid.NewGuid() };
        var courseId = Guid.NewGuid();
        var courseRepo = CreateRepoMock<Course>();
        courseRepo.Setup(r => r.GetByIdAsync(courseId)).ReturnsAsync(new Course { Id = courseId, DepartmentId = Guid.NewGuid() });

        _unitOfWorkMock.Setup(u => u.Repository<Student>()).Returns(CreateRepoMock(new[] { student }).Object);
        _unitOfWorkMock.Setup(u => u.Repository<Course>()).Returns(courseRepo.Object);

        var sut = new StudentPortalService(_unitOfWorkMock.Object);
        var ok = await sut.EnrollInCourseAsync("stu-1", courseId);

        ok.Should().BeFalse();
    }

    [Fact]
    public async Task StudentPortalService_DropCourseAsync_ShouldRemoveEnrollment()
    {
        var studentId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var semId = Guid.NewGuid();
        var enrollment = new Enrollment { Id = Guid.NewGuid(), StudentId = studentId, CourseId = courseId, SemesterId = semId };
        var enrollmentRepo = CreateRepoMock(new[] { enrollment });

        _unitOfWorkMock.Setup(u => u.Repository<Student>()).Returns(CreateRepoMock(new[] { new Student { Id = studentId, UserId = "stu-1" } }).Object);
        _unitOfWorkMock.Setup(u => u.Repository<Semester>()).Returns(CreateRepoMock(new[] { new Semester { Id = semId, IsActive = true } }).Object);
        _unitOfWorkMock.Setup(u => u.Repository<Enrollment>()).Returns(enrollmentRepo.Object);
        _unitOfWorkMock.Setup(u => u.CompleteAsync()).ReturnsAsync(1);

        var sut = new StudentPortalService(_unitOfWorkMock.Object);
        var ok = await sut.DropCourseAsync("stu-1", courseId);

        ok.Should().BeTrue();
        enrollmentRepo.Verify(r => r.Remove(enrollment), Times.Once);
    }

    // 5. AdminPortalService
    [Fact]
    public async Task AdminPortalService_CreateDepartmentAsync_ShouldRejectDuplicateCode()
    {
        var depts = new[] { new Department { Id = Guid.NewGuid(), Code = "SE", Name = "Software Engineering" } };
        _unitOfWorkMock.Setup(u => u.Repository<Department>()).Returns(CreateRepoMock(depts).Object);

        var sut = new AdminPortalService(_unitOfWorkMock.Object);
        var ok = await sut.CreateDepartmentAsync(new CreateDepartmentDto { Code = "se", Name = "Duplicate" });

        ok.Should().BeFalse();
    }

    [Fact]
    public async Task AdminPortalService_DeleteDepartmentAsync_ShouldBlockWhenHasStudents()
    {
        var deptId = Guid.NewGuid();
        var deptRepo = CreateRepoMock<Department>();
        deptRepo.Setup(r => r.GetByIdAsync(deptId)).ReturnsAsync(new Department { Id = deptId, Code = "SE" });

        _unitOfWorkMock.Setup(u => u.Repository<Department>()).Returns(deptRepo.Object);
        _unitOfWorkMock.Setup(u => u.Repository<Student>()).Returns(CreateRepoMock(new[] { new Student { DepartmentId = deptId } }).Object);
        _unitOfWorkMock.Setup(u => u.Repository<Faculty>()).Returns(CreateRepoMock<Faculty>().Object);
        _unitOfWorkMock.Setup(u => u.Repository<Course>()).Returns(CreateRepoMock<Course>().Object);

        var sut = new AdminPortalService(_unitOfWorkMock.Object);
        var ok = await sut.DeleteDepartmentAsync(deptId);

        ok.Should().BeFalse();
    }

    [Fact]
    public async Task AdminPortalService_GetDashboardStatsAsync_ShouldCountActiveEnrollmentsOnly()
    {
        var activeSemId = Guid.NewGuid();
        var oldSemId = Guid.NewGuid();
        _unitOfWorkMock.Setup(u => u.Repository<Student>()).Returns(CreateRepoMock(new[] { new Student(), new Student() }).Object);
        _unitOfWorkMock.Setup(u => u.Repository<Course>()).Returns(CreateRepoMock(new[] { new Course() }).Object);
        _unitOfWorkMock.Setup(u => u.Repository<Faculty>()).Returns(CreateRepoMock<Faculty>().Object);
        _unitOfWorkMock.Setup(u => u.Repository<Department>()).Returns(CreateRepoMock<Department>().Object);
        _unitOfWorkMock.Setup(u => u.Repository<Semester>()).Returns(CreateRepoMock(new[]
        {
            new Semester { Id = activeSemId, IsActive = true },
            new Semester { Id = oldSemId, IsActive = false }
        }).Object);
        _unitOfWorkMock.Setup(u => u.Repository<Enrollment>()).Returns(CreateRepoMock(new[]
        {
            new Enrollment { SemesterId = activeSemId },
            new Enrollment { SemesterId = oldSemId }
        }).Object);

        var sut = new AdminPortalService(_unitOfWorkMock.Object);
        var stats = await sut.GetDashboardStatsAsync();

        stats.TotalStudents.Should().Be(2);
        stats.ActiveEnrollments.Should().Be(1);
    }

    // 6. AnnouncementService
    [Fact]
    public async Task AnnouncementService_GetAnnouncementsForRoleAsync_ShouldIncludeGlobalAndMatchingRole()
    {
        var items = new[]
        {
            new Announcement { Title = "All", TargetRole = null, CreatedByUserId = "u1" },
            new Announcement { Title = "Students Only", TargetRole = "Student", CreatedByUserId = "u1" },
            new Announcement { Title = "Faculty Only", TargetRole = "Faculty", CreatedByUserId = "u1" }
        };
        _unitOfWorkMock.Setup(u => u.Repository<Announcement>()).Returns(CreateRepoMock(items).Object);
        _unitOfWorkMock.Setup(u => u.Repository<AppUser>()).Returns(CreateRepoMock<AppUser>().Object);

        var sut = new AnnouncementService(_unitOfWorkMock.Object);
        var result = (await sut.GetAnnouncementsForRoleAsync("Student")).ToList();

        result.Should().HaveCount(2);
        result.Should().NotContain(a => a.Title == "Faculty Only");
    }

    [Fact]
    public async Task AnnouncementService_TogglePinAsync_ShouldFlipIsPinned()
    {
        var id = Guid.NewGuid();
        var item = new Announcement { Id = id, IsPinned = false };
        var repo = CreateRepoMock(new[] { item });
        repo.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(item);
        _unitOfWorkMock.Setup(u => u.Repository<Announcement>()).Returns(repo.Object);
        _unitOfWorkMock.Setup(u => u.CompleteAsync()).ReturnsAsync(1);

        var sut = new AnnouncementService(_unitOfWorkMock.Object);
        var ok = await sut.TogglePinAsync(id);

        ok.Should().BeTrue();
        item.IsPinned.Should().BeTrue();
    }

    // 7. SemesterService
    [Fact]
    public async Task SemesterService_SetActiveAsync_ShouldActivateTargetAndDeactivateOthers()
    {
        var s1 = new Semester { Id = Guid.NewGuid(), Name = "Fall 2026", IsActive = true };
        var s2 = new Semester { Id = Guid.NewGuid(), Name = "Spring 2027", IsActive = false };
        var repo = CreateRepoMock(new[] { s1, s2 });
        _unitOfWorkMock.Setup(u => u.Repository<Semester>()).Returns(repo.Object);
        _unitOfWorkMock.Setup(u => u.CompleteAsync()).ReturnsAsync(1);

        var sut = new SemesterService(_unitOfWorkMock.Object);
        var ok = await sut.SetActiveAsync(s2.Id);

        ok.Should().BeTrue();
        s1.IsActive.Should().BeFalse();
        s2.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task SemesterService_DeleteAsync_ShouldReturnFalseWhenHasEnrollments()
    {
        var semId = Guid.NewGuid();
        var semRepo = CreateRepoMock<Semester>();
        semRepo.Setup(r => r.GetByIdAsync(semId)).ReturnsAsync(new Semester { Id = semId });

        _unitOfWorkMock.Setup(u => u.Repository<Semester>()).Returns(semRepo.Object);
        _unitOfWorkMock.Setup(u => u.Repository<Enrollment>()).Returns(CreateRepoMock(new[] { new Enrollment { SemesterId = semId } }).Object);

        var sut = new SemesterService(_unitOfWorkMock.Object);
        var ok = await sut.DeleteAsync(semId);

        ok.Should().BeFalse();
    }
}
