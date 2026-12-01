using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SIMS.Domain.Entities;

namespace SIMS.Persistence.Data;

public class ApplicationDbContext : IdentityDbContext<AppUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<Student> Students { get; set; }
    public DbSet<Faculty> Faculties { get; set; }
    public DbSet<Department> Departments { get; set; }
    public DbSet<Course> Courses { get; set; }
    public DbSet<Enrollment> Enrollments { get; set; }
    public DbSet<Semester> Semesters { get; set; }
    public DbSet<AcademicRecord> AcademicRecords { get; set; }
    public DbSet<AuditLog> AuditLogs { get; set; }
    public DbSet<Announcement> Announcements { get; set; }
    public DbSet<Attendance> Attendances { get; set; }
    public DbSet<TuitionFee> TuitionFees { get; set; }
    public DbSet<UserNotification> UserNotifications { get; set; }
    public DbSet<GradeAppeal> GradeAppeals { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<GradeAppeal>()
            .HasOne(g => g.Student)
            .WithMany()
            .HasForeignKey(g => g.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<GradeAppeal>()
            .HasOne(g => g.Course)
            .WithMany()
            .HasForeignKey(g => g.CourseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<UserNotification>()
            .HasOne(u => u.User)
            .WithMany()
            .HasForeignKey(u => u.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Soft delete
        //
        // NOTE: Global query filters are deliberately NOT used here.
        // A global filter on the principal (Student/Course) is automatically propagated to the
        // dependent (Enrollment/AcademicRecord) by EF Core. That would hide enrollment rows whose
        // student/course was soft-deleted, breaking business rules such as "already enrolled?"
        // checks and duplicating rows. Soft-delete filtering is instead applied at the repository
        // layer (GenericRepository), which keeps the data visible to business logic while still
        // hiding deleted rows from list screens.
        // See: https://learn.microsoft.com/ef/core/querying/filters#disjoint-required-fks

        // One-to-One User -> Student/Faculty
        builder.Entity<Student>()
            .HasOne(s => s.User)
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Faculty>()
            .HasOne(f => f.User)
            .WithMany()
            .HasForeignKey(f => f.UserId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        // Disable cascading deletes on potentially conflicting relationships
        builder.Entity<Enrollment>()
            .HasOne(e => e.Student)
            .WithMany(s => s.Enrollments)
            .HasForeignKey(e => e.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Enrollment>()
            .HasOne(e => e.Course)
            .WithMany(c => c.Enrollments)
            .HasForeignKey(e => e.CourseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Enrollment>()
            .HasOne(e => e.Semester)
            .WithMany(s => s.Enrollments)
            .HasForeignKey(e => e.SemesterId)
            .OnDelete(DeleteBehavior.Restrict);

        // A student can only register a course once per semester.
        builder.Entity<Enrollment>()
            .HasIndex(e => new { e.StudentId, e.CourseId, e.SemesterId })
            .IsUnique()
            .HasDatabaseName("IX_Enrollments_Student_Course_Semester");
            
        builder.Entity<Course>()
            .HasOne(c => c.Department)
            .WithMany(d => d.Courses)
            .HasForeignKey(c => c.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);
            
        builder.Entity<Faculty>()
            .HasOne(f => f.Department)
            .WithMany(d => d.Faculties)
            .HasForeignKey(f => f.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);
            
        builder.Entity<Student>()
            .HasOne(s => s.Department)
            .WithMany(d => d.Students)
            .HasForeignKey(s => s.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        var isNpgsql = Database.IsNpgsql();
        var activeFilter = isNpgsql ? "\"IsDeleted\" = false" : "[IsDeleted] = 0";
        var userActiveFilter = isNpgsql
            ? "\"UserId\" IS NOT NULL AND \"IsDeleted\" = false"
            : "[UserId] IS NOT NULL AND [IsDeleted] = 0";

        // A user account can only be linked to one student profile / one faculty profile.
        // These unique indexes prevent duplicate rows when two requests race (e.g. parallel
        // Google OAuth callbacks for the same account).
        // The filter excludes soft-deleted rows so a code/account can be reused after removal.
        builder.Entity<Student>()
            .HasIndex(s => s.UserId)
            .IsUnique()
            .HasFilter(userActiveFilter)
            .HasDatabaseName("IX_Students_UserId");

        builder.Entity<Faculty>()
            .HasIndex(f => f.UserId)
            .IsUnique()
            .HasFilter(userActiveFilter)
            .HasDatabaseName("IX_Faculties_UserId");

        // Student code must be unique.
        builder.Entity<Student>()
            .HasIndex(s => s.StudentId)
            .IsUnique()
            .HasFilter(activeFilter)
            .HasDatabaseName("IX_Students_StudentId");

        // Attendance & Tuition configuration
        builder.Entity<Attendance>()
            .HasOne(a => a.Course)
            .WithMany()
            .HasForeignKey(a => a.CourseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Attendance>()
            .HasOne(a => a.Student)
            .WithMany()
            .HasForeignKey(a => a.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Attendance>()
            .HasIndex(a => new { a.StudentId, a.CourseId, a.Date })
            .IsUnique()
            .HasFilter(activeFilter)
            .HasDatabaseName("IX_Attendances_Student_Course_Date");

        builder.Entity<TuitionFee>()
            .HasOne(t => t.Student)
            .WithMany()
            .HasForeignKey(t => t.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<TuitionFee>()
            .HasOne(t => t.Semester)
            .WithMany()
            .HasForeignKey(t => t.SemesterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<TuitionFee>()
            .Property(t => t.TotalAmount)
            .HasColumnType("decimal(18,2)");

        builder.Entity<TuitionFee>()
            .Property(t => t.PaidAmount)
            .HasColumnType("decimal(18,2)");

        builder.Entity<TuitionFee>()
            .HasIndex(t => new { t.StudentId, t.SemesterId })
            .IsUnique()
            .HasFilter(activeFilter)
            .HasDatabaseName("IX_TuitionFees_Student_Semester");
    }
}
