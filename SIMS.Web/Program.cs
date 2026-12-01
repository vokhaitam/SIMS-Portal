using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;
using SIMS.Persistence.Data;
using SIMS.Persistence.Repositories;
using SIMS.Application.Interfaces;
using SIMS.Application.Services;
using SIMS.Web.Areas.Identity.Pages.Account;

// Allow DateTime without explicit UTC kind in PostgreSQL
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

// Add Database (supports PostgreSQL on Render and SQL Server locally)
var rawConnectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(rawConnectionString))
{
    rawConnectionString = Environment.GetEnvironmentVariable("DATABASE_URL");
}

static bool IsPostgresConnection(string? conn) =>
    !string.IsNullOrWhiteSpace(conn) &&
    (conn.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
     conn.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase) ||
     conn.Contains("Host=", StringComparison.OrdinalIgnoreCase));

static string NormalizePostgresConnection(string conn)
{
    if (!conn.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
        !conn.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
    {
        return conn;
    }

    var uri = new Uri(conn);
    var userInfo = uri.UserInfo.Split(':', 2);
    var username = Uri.UnescapeDataString(userInfo[0]);
    var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;
    var database = uri.AbsolutePath.TrimStart('/');
    var port = uri.Port > 0 ? uri.Port : 5432;

    return $"Host={uri.Host};Port={port};Database={database};Username={username};Password={password};SSL Mode=Prefer;Trust Server Certificate=true";
}

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    if (IsPostgresConnection(rawConnectionString))
    {
        options.UseNpgsql(NormalizePostgresConnection(rawConnectionString!));
    }
    else
    {
        options.UseSqlServer(rawConnectionString);
    }
});

// Add Identity
builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireDigit = false;
})
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultUI()
    .AddDefaultTokenProviders();

// Add social login providers (Google, Facebook, GitHub, Microsoft - enabled when credentials are configured)
ExternalLoginConfig.Configure(builder.Configuration);

var authBuilder = builder.Services.AddAuthentication();

if (ExternalLoginConfig.GoogleEnabled)
{
    authBuilder.AddGoogle(options =>
    {
        options.ClientId = builder.Configuration["Authentication:Google:ClientId"]!;
        options.ClientSecret = builder.Configuration["Authentication:Google:ClientSecret"]!;
        options.CallbackPath = "/signin-google";
        options.SaveTokens = true;
        options.Scope.Clear();
        options.Scope.Add("email");
        options.Scope.Add("profile");
    });
}

if (ExternalLoginConfig.FacebookEnabled)
{
    authBuilder.AddFacebook(options =>
    {
        options.AppId = builder.Configuration["Authentication:Facebook:AppId"]!;
        options.AppSecret = builder.Configuration["Authentication:Facebook:AppSecret"]!;
        options.CallbackPath = "/signin-facebook";
        options.SaveTokens = true;
        options.Scope.Add("email");
        options.Fields.Add("email");
        options.Fields.Add("name");
    });
}

if (ExternalLoginConfig.GitHubEnabled)
{
    authBuilder.AddGitHub(options =>
    {
        options.ClientId = builder.Configuration["Authentication:GitHub:ClientId"]!;
        options.ClientSecret = builder.Configuration["Authentication:GitHub:ClientSecret"]!;
        options.CallbackPath = "/signin-github";
        options.SaveTokens = true;
        options.Scope.Add("user:email");
    });
}

if (ExternalLoginConfig.MicrosoftEnabled)
{
    authBuilder.AddMicrosoftAccount(options =>
    {
        options.ClientId = builder.Configuration["Authentication:Microsoft:ClientId"]!;
        options.ClientSecret = builder.Configuration["Authentication:Microsoft:ClientSecret"]!;
        options.CallbackPath = "/signin-microsoft";
        options.SaveTokens = true;
    });
}

// Add DI for Repositories and Unit of Work
builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// Add DI for Services
builder.Services.AddScoped<IStudentService, StudentService>();
builder.Services.AddScoped<IFacultyService, FacultyService>();
builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<IStudentPortalService, StudentPortalService>();
builder.Services.AddScoped<IAdminPortalService, AdminPortalService>();
builder.Services.AddScoped<IAnnouncementService, AnnouncementService>();
builder.Services.AddScoped<ISemesterService, SemesterService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IAttendanceService, AttendanceService>();
builder.Services.AddScoped<ITuitionService, TuitionService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IGradeAppealService, GradeAppealService>();
builder.Services.AddScoped<ITimetableService, TimetableService>();
builder.Services.AddScoped<IAuditService, AuditService>();

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();
builder.Services.AddSignalR();

var app = builder.Build();

// Seed data
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        await DbInitializer.SeedUsersAndRolesAsync(services);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred seeding the DB.");
    }
}

// Trust reverse proxy headers (required for HTTPS OAuth callbacks on Render)
var forwardedOptions = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
};
forwardedOptions.KnownNetworks.Clear();
forwardedOptions.KnownProxies.Clear();
app.UseForwardedHeaders(forwardedOptions);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.UseStaticFiles();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();
app.MapHub<SIMS.Web.Hubs.NotificationHub>("/notificationHub");

app.Run();
