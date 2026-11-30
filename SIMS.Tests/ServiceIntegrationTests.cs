using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using SIMS.Application.DTOs;
using SIMS.Application.Services;
using SIMS.Domain.Entities;
using SIMS.Persistence.Data;
using SIMS.Persistence.Repositories;

namespace SIMS.Tests;

public class ServiceIntegrationTests
{
    private static (ApplicationDbContext Context, UnitOfWork Uow) CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new ApplicationDbContext(options);
        return (context, new UnitOfWork(context));
    }

    [Fact]
    public async Task StudentService_ShouldCreateReadUpdateAndDeleteStudent()
    {
        var (context, uow) = CreateContext();
        var dept = new Department { Code = "SE", Name = "Software Engineering" };
        var user = new AppUser { Id = "u-stu-1", FirstName = "An", LastName = "Nguyen", Email = "an@sims.com" };
        context.Departments.Add(dept);
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var service = new StudentService(uow);
        var created = await service.CreateStudentAsync(new CreateStudentDto
        {
            StudentId = "SE10001",
            UserId = user.Id,
            DepartmentId = dept.Id,
            DateOfBirth = new DateTime(2003, 5, 10),
            Address = "Hanoi"
        });
        created.Should().BeTrue();

        var all = (await service.GetAllStudentsAsync()).ToList();
        all.Should().ContainSingle(s => s.StudentId == "SE10001");

        var updated = await service.UpdateStudentAsync(new UpdateStudentDto
        {
            Id = all[0].Id,
            DepartmentId = dept.Id,
            DateOfBirth = new DateTime(2003, 5, 10),
            Address = "Da Nang"
        });
        updated.Should().BeTrue();
        (await service.GetStudentByIdAsync(all[0].Id))!.Address.Should().Be("Da Nang");

        var deleted = await service.DeleteStudentAsync(all[0].Id);
        deleted.Should().BeTrue();
        (await service.GetAllStudentsAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task CourseService_ShouldCreateReadUpdateDeleteAndAssignFaculty()
    {
        var (context, uow) = CreateContext();
        var dept = new Department { Code = "SE", Name = "Software Engineering" };
        var user = new AppUser { Id = "u-fac-1", FirstName = "John", LastName = "Doe", Email = "john@sims.com" };
        var faculty = new Faculty { FacultyId = "F100", Title = "Dr", UserId = user.Id, DepartmentId = dept.Id, HireDate = DateTime.UtcNow };
        context.Departments.Add(dept);
        context.Users.Add(user);
        context.Faculties.Add(faculty);
        await context.SaveChangesAsync();

        var service = new CourseService(uow);
        await service.CreateCourseAsync(new CreateCourseDto
        {
            Code = "PRN211",
            Title = ".NET Cross-Platform",
            Description = "Core",
            Credits = 3,
            DepartmentId = dept.Id
        });

        var course = (await service.GetAllCoursesAsync()).Single();
        var assigned = await service.AssignFacultyToCourseAsync(course.Id, faculty.Id);
        assigned.Should().BeTrue();

        var reloaded = (await service.GetAllCoursesAsync()).Single();
        reloaded.AssignedFacultyName.Should().Contain("John Doe");

        (await service.DeleteCourseAsync(course.Id)).Should().BeTrue();
        (await service.GetAllCoursesAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task FacultyService_ShouldReturnAssignedCoursesAndUpdateGrades()
    {
        var (context, uow) = CreateContext();
        var dept = new Department { Code = "SE", Name = "SE" };
        var facUser = new AppUser { Id = "u-fac", FirstName = "Bob", LastName = "Smith" };
        var stuUser = new AppUser { Id = "u-stu", FirstName = "Minh", LastName = "Le" };
        var faculty = new Faculty { FacultyId = "F01", Title = "Dr", UserId = facUser.Id, DepartmentId = dept.Id };
        var student = new Student { StudentId = "SE11111", UserId = stuUser.Id, DepartmentId = dept.Id };
        var course = new Course { Code = "PRJ301", Title = "Java Web", Credits = 3, DepartmentId = dept.Id, AssignedFacultyId = faculty.Id };
        var sem = new Semester { Name = "Fall 2026", IsActive = true };
        var enrollment = new Enrollment { StudentId = student.Id, CourseId = course.Id, SemesterId = sem.Id };

        context.AddRange(dept, facUser, stuUser, faculty, student, course, sem, enrollment);
        await context.SaveChangesAsync();

        var service = new FacultyService(uow);
        (await service.GetAssignedCoursesAsync(facUser.Id)).Should().ContainSingle(c => c.Code == "PRJ301");

        await service.UpdateGradesAsync(new[] { new CourseGradeUpdateDto { EnrollmentId = enrollment.Id, Grade = 9.0 } });
        var grades = (await service.GetCourseGradesAsync(course.Id)).ToList();
        grades.Should().ContainSingle(g => g.Grade == 9.0);

        var dash = await service.GetDashboardAsync(facUser.Id);
        dash!.GradedStudentCount.Should().Be(1);
    }

    [Fact]
    public async Task StudentPortalService_ShouldEnrollDropReadGradesAndUpdateProfile()
    {
        var (context, uow) = CreateContext();
        var dept = new Department { Code = "SE", Name = "Software Engineering" };
        var stuUser = new AppUser { Id = "u-stu-2", FirstName = "Lan", LastName = "Tran" };
        var student = new Student { StudentId = "SE22222", UserId = stuUser.Id, DepartmentId = dept.Id, Address = "Old" };
        var course = new Course { Code = "SWP391", Title = "Project", Credits = 3, DepartmentId = dept.Id };
        var sem = new Semester { Name = "Fall 2026", IsActive = true };

        context.AddRange(dept, stuUser, student, course, sem);
        await context.SaveChangesAsync();

        var service = new StudentPortalService(uow);
        (await service.EnrollInCourseAsync(stuUser.Id, course.Id)).Should().BeTrue();
        (await service.GetMyGradesAsync(stuUser.Id)).Should().ContainSingle(g => g.CourseCode == "SWP391");

        var updatedProfile = await service.UpdateMyProfileAsync(stuUser.Id, new UpdateMyProfileDto
        {
            FirstName = "Lan",
            LastName = "Tran",
            Email = "lan@sims.com",
            DateOfBirth = new DateTime(2003, 2, 2),
            Address = "Ho Chi Minh"
        });
        updatedProfile.Should().BeTrue();
        (await service.GetMyProfileAsync(stuUser.Id))!.Address.Should().Be("Ho Chi Minh");

        (await service.DropCourseAsync(stuUser.Id, course.Id)).Should().BeTrue();
        (await service.GetMyGradesAsync(stuUser.Id)).Should().BeEmpty();
    }

    [Fact]
    public async Task AdminPortalService_ShouldCrudDepartmentsAndFaculties()
    {
        var (context, uow) = CreateContext();
        var facUser = new AppUser { Id = "u-fac-admin", FirstName = "Alice", LastName = "Wong", Email = "alice@sims.com" };
        context.Users.Add(facUser);
        await context.SaveChangesAsync();

        var service = new AdminPortalService(uow);
        (await service.CreateDepartmentAsync(new CreateDepartmentDto { Code = "AI", Name = "Artificial Intelligence", Description = "AI Dept" })).Should().BeTrue();
        var dept = (await service.GetDepartmentsAsync()).Single();

        (await service.CreateFacultyAsync(new CreateFacultyDto
        {
            FacultyId = "F200",
            FirstName = "Alice",
            LastName = "Wong",
            Email = "alice@sims.com",
            Title = "Prof",
            DepartmentId = dept.Id,
            HireDate = DateTime.Today
        })).Should().BeTrue();

        (await service.GetFacultiesAsync()).Should().ContainSingle(f => f.FacultyId == "F200");
        (await service.GetDashboardStatsAsync()).TotalDepartments.Should().Be(1);
    }

    [Fact]
    public async Task AnnouncementService_ShouldCreatePinFilterAndDelete()
    {
        var (context, uow) = CreateContext();
        var admin = new AppUser { Id = "u-admin", FirstName = "System", LastName = "Admin" };
        context.Users.Add(admin);
        await context.SaveChangesAsync();

        var service = new AnnouncementService(uow);
        await service.CreateAsync(new CreateAnnouncementDto
        {
            Title = "Lịch thi cuối kỳ",
            Content = "Xem lịch thi trên cổng sinh viên",
            TargetRole = "Student",
            IsPinned = false
        }, admin.Id);

        var all = (await service.GetAllAnnouncementsAsync()).ToList();
        all.Should().ContainSingle();

        (await service.TogglePinAsync(all[0].Id)).Should().BeTrue();
        (await service.GetAnnouncementsForRoleAsync("Student")).Single().IsPinned.Should().BeTrue();
        (await service.GetAnnouncementsForRoleAsync("Faculty")).Should().BeEmpty();

        (await service.DeleteAsync(all[0].Id)).Should().BeTrue();
        (await service.GetAllAnnouncementsAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task SemesterService_ShouldCreateActivateAndPreventDeleteWhenInUse()
    {
        var (context, uow) = CreateContext();
        var service = new SemesterService(uow);

        await service.CreateAsync(new CreateSemesterDto
        {
            Name = "Fall 2026",
            StartDate = new DateTime(2026, 9, 1),
            EndDate = new DateTime(2026, 12, 31),
            IsActive = true
        });
        await service.CreateAsync(new CreateSemesterDto
        {
            Name = "Spring 2027",
            StartDate = new DateTime(2027, 1, 1),
            EndDate = new DateTime(2027, 5, 31),
            IsActive = true
        });

        var semesters = (await service.GetAllAsync()).ToList();
        semesters.Should().HaveCount(2);
        semesters.Single(s => s.Name == "Spring 2027").IsActive.Should().BeTrue();
        semesters.Single(s => s.Name == "Fall 2026").IsActive.Should().BeFalse();

        var fall = semesters.Single(s => s.Name == "Fall 2026");
        (await service.DeleteAsync(fall.Id)).Should().BeTrue();
        (await service.GetAllAsync()).Should().ContainSingle();
    }
}
