using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Domain.Entities;

namespace SIMS.Persistence.Data;

public static class DbInitializer
{
    public static async Task SeedUsersAndRolesAsync(IServiceProvider serviceProvider)
    {
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<AppUser>>();
        var context = serviceProvider.GetRequiredService<ApplicationDbContext>();

        // Ensure database is created
        if (context.Database.IsNpgsql())
        {
            await context.Database.EnsureCreatedAsync();
        }
        else
        {
            await context.Database.MigrateAsync();
        }

        string[] roleNames = { "Administrator", "Faculty", "Student" };
        foreach (var roleName in roleNames)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        // 1. Create Admin
        var adminEmail = "admin@sims.com";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser == null)
        {
            adminUser = new AppUser { UserName = adminEmail, Email = adminEmail, EmailConfirmed = true, FirstName = "System", LastName = "Admin" };
            await userManager.CreateAsync(adminUser, "Admin@123");
            await userManager.AddToRoleAsync(adminUser, "Administrator");
        }

        // 2. Create Departments
        var depts = new List<Department>
        {
            new Department { Code = "SE", Name = "Software Engineering", Description = "Khoa Kỹ thuật Phần mềm" },
            new Department { Code = "BA", Name = "Business Administration", Description = "Khoa Quản trị Kinh doanh" },
            new Department { Code = "GD", Name = "Graphic Design", Description = "Khoa Thiết kế Đồ họa" }
        };

        foreach (var d in depts)
        {
            var existingDept = await context.Departments.FirstOrDefaultAsync(x => x.Code == d.Code);
            if (existingDept == null)
            {
                context.Departments.Add(d);
            }
            else if (existingDept.IsDeleted)
            {
                existingDept.IsDeleted = false;
            }
        }
        await context.SaveChangesAsync();

        var seDept = await context.Departments.FirstAsync(d => d.Code == "SE");
        var baDept = await context.Departments.FirstAsync(d => d.Code == "BA");
        var gdDept = await context.Departments.FirstAsync(d => d.Code == "GD");

        // 3. Create Faculties (3 faculties)
        var facultiesData = new[]
        {
            new { Email = "faculty@sims.com", First = "John", Last = "Doe", FId = "F123", Dept = seDept.Id },
            new { Email = "faculty2@sims.com", First = "Alice", Last = "Wong", FId = "F124", Dept = baDept.Id },
            new { Email = "faculty3@sims.com", First = "Bob", Last = "Smith", FId = "F125", Dept = gdDept.Id }
        };

        foreach (var f in facultiesData)
        {
            var user = await userManager.FindByEmailAsync(f.Email);
            if (user == null)
            {
                user = new AppUser { UserName = f.Email, Email = f.Email, EmailConfirmed = true, FirstName = f.First, LastName = f.Last };
                await userManager.CreateAsync(user, "Faculty@123");
                await userManager.AddToRoleAsync(user, "Faculty");
            }
            var existingFaculty = await context.Faculties
                .FirstOrDefaultAsync(x => x.UserId == user.Id || x.FacultyId == f.FId);
            if (existingFaculty == null)
            {
                context.Faculties.Add(new Faculty { UserId = user.Id, FacultyId = f.FId, Title = "Dr", HireDate = DateTime.UtcNow.AddYears(-5), DepartmentId = f.Dept });
            }
            else if (existingFaculty.IsDeleted)
            {
                existingFaculty.IsDeleted = false;
                existingFaculty.UserId = user.Id;
                existingFaculty.DepartmentId = f.Dept;
            }
        }
        await context.SaveChangesAsync();

        // 4. Remove previously seeded dummy students (keep real registered users intact)
        var demoStudentEmails = new[]
        {
            "student@sims.com",
            "se11111@sims.com",
            "se22222@sims.com",
            "se33333@sims.com",
            "se44444@sims.com",
            "ba55555@sims.com",
            "ba66666@sims.com",
            "ba77777@sims.com",
            "gd88888@sims.com",
            "gd99999@sims.com"
        };

        var demoUsers = await context.Users
            .Where(u => u.Email != null && demoStudentEmails.Contains(u.Email))
            .ToListAsync();

        if (demoUsers.Count > 0)
        {
            var demoUserIds = demoUsers.Select(u => u.Id).ToList();
            var demoStudents = await context.Students
                .IgnoreQueryFilters()
                .Where(s => demoUserIds.Contains(s.UserId))
                .ToListAsync();

            if (demoStudents.Count > 0)
            {
                var demoStudentIds = demoStudents.Select(s => s.Id).ToList();

                context.GradeAppeals.RemoveRange(await context.GradeAppeals.IgnoreQueryFilters().Where(g => demoStudentIds.Contains(g.StudentId)).ToListAsync());
                context.Attendances.RemoveRange(await context.Attendances.IgnoreQueryFilters().Where(a => demoStudentIds.Contains(a.StudentId)).ToListAsync());
                context.TuitionFees.RemoveRange(await context.TuitionFees.IgnoreQueryFilters().Where(t => demoStudentIds.Contains(t.StudentId)).ToListAsync());
                context.AcademicRecords.RemoveRange(await context.AcademicRecords.IgnoreQueryFilters().Where(r => demoStudentIds.Contains(r.StudentId)).ToListAsync());
                context.Enrollments.RemoveRange(await context.Enrollments.IgnoreQueryFilters().Where(e => demoStudentIds.Contains(e.StudentId)).ToListAsync());
                context.Students.RemoveRange(demoStudents);
                await context.SaveChangesAsync();
            }

            foreach (var u in demoUsers)
            {
                await userManager.DeleteAsync(u);
            }
        }

        // 5. Create Courses (5 courses)
        var f1 = await context.Faculties.FirstOrDefaultAsync(f => f.FacultyId == "F123");
        var f2 = await context.Faculties.FirstOrDefaultAsync(f => f.FacultyId == "F124");
        var f3 = await context.Faculties.FirstOrDefaultAsync(f => f.FacultyId == "F125");

        var coursesData = new[]
        {
            new { Code = "PRN211", Title = "Basic Cross-Platform App with .NET", Credits = 3, Dept = seDept.Id, Fac = f1?.Id },
            new { Code = "PRJ301", Title = "Java Web Application", Credits = 3, Dept = seDept.Id, Fac = f1?.Id },
            new { Code = "MGT101", Title = "Introduction to Management", Credits = 3, Dept = baDept.Id, Fac = f2?.Id },
            new { Code = "MKT201", Title = "Marketing Principles", Credits = 3, Dept = baDept.Id, Fac = f2?.Id },
            new { Code = "DSG101", Title = "Color Theory", Credits = 3, Dept = gdDept.Id, Fac = f3?.Id }
        };

        foreach (var c in coursesData)
        {
            // Check by code (including soft-deleted rows) so the seed never creates duplicates.
            var existingCourse = await context.Courses.FirstOrDefaultAsync(x => x.Code == c.Code);
            if (existingCourse == null)
            {
                context.Courses.Add(new Course { Code = c.Code, Title = c.Title, Description = "Sample description", Credits = c.Credits, DepartmentId = c.Dept, AssignedFacultyId = c.Fac });
            }
            else if (existingCourse.IsDeleted)
            {
                existingCourse.IsDeleted = false;
            }
        }
        await context.SaveChangesAsync();

        // 6. Create Semesters
        var fallSemester = await context.Semesters.FirstOrDefaultAsync(s => s.Name == "Fall 2026");
        if (fallSemester == null)
        {
            fallSemester = new Semester { Name = "Fall 2026", StartDate = new DateTime(2026, 9, 1), EndDate = new DateTime(2026, 12, 31), IsActive = true };
            context.Semesters.Add(fallSemester);
        }
        else
        {
            fallSemester.IsDeleted = false;
        }

        var springSemester = await context.Semesters.FirstOrDefaultAsync(s => s.Name == "Spring 2026");
        if (springSemester == null)
        {
            context.Semesters.Add(new Semester { Name = "Spring 2026", StartDate = new DateTime(2026, 1, 1), EndDate = new DateTime(2026, 5, 31), IsActive = false });
        }
        else
        {
            springSemester.IsDeleted = false;
        }
        await context.SaveChangesAsync();
    }
}
