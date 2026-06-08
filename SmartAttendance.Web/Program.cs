using System;
using System.Text;
using System.Threading.Tasks;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using SmartAttendance.Application.Mappings;
using SmartAttendance.Application.Validators;
using SmartAttendance.Core.Interfaces;
using SmartAttendance.Infrastructure.Data;
using SmartAttendance.Infrastructure.Repositories;
using SmartAttendance.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .CreateLogger();

builder.Host.UseSerilog();

// Configure MVC and Web API
builder.Services.AddControllersWithViews();
builder.Services.AddEndpointsApiExplorer();

// Configure Database Connection with Linux SQLite Fallback
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
bool useSqlite = false;

if (!System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.Windows))
{
    if (connectionString != null && connectionString.Contains("(localdb)", StringComparison.OrdinalIgnoreCase))
    {
        useSqlite = true;
    }
}

if (useSqlite)
{
    var sqlitePath = builder.Configuration.GetConnectionString("SqliteConnection");
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlite(sqlitePath, b => b.MigrationsAssembly("SmartAttendance.Infrastructure")));
    Log.Information("Using SQLite Database Fallback on Linux.");
}
else
{
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlServer(connectionString, b => b.MigrationsAssembly("SmartAttendance.Infrastructure")));
    Log.Information("Using SQL Server Database.");
}

// Register Repositories and Services
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IAttendanceService, AttendanceService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IQrCodeService, QrCodeService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IAcademicService, AcademicService>();

// Register AutoMapper
builder.Services.AddAutoMapper(cfg => cfg.AddProfile<MappingProfile>());

// Register FluentValidation
builder.Services.AddValidatorsFromAssemblyContaining<LoginRequestValidator>();
builder.Services.AddFluentValidationAutoValidation();

// Configure Authentication (Cookies for MVC Views + JWT for Web APIs)
var jwtSecret = builder.Configuration["Jwt:Secret"] ?? "SuperSecretKeyEnsureToChangeThisInProduction123!";
var key = Encoding.UTF8.GetBytes(jwtSecret);

builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
})
.AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(2);
})
.AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "SmartAttendance",
        ValidAudience = builder.Configuration["Jwt:Audience"] ?? "SmartAttendanceWeb",
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ClockSkew = TimeSpan.Zero
    };
});

// Configure Swagger UI for APIs
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Smart University Management System API", Version = "v1" });
    
    // JWT Security Scheme
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Seed data and create database on startup
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        await DbInitializer.SeedAsync(context);
        Log.Information("Database successfully seeded.");
    }
    catch (Exception ex)
    {
        Log.Error(ex, "An error occurred while seeding the database.");
    }
}

// HTTP pipeline configuration
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// Enforce port-based role routing
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true)
    {
        int port = context.Request.Host.Port ?? context.Connection.LocalPort;
        var path = context.Request.Path.Value ?? "";

        // Don't intercept static assets, logout, or access denied
        if (!path.StartsWith("/Account/Logout", StringComparison.OrdinalIgnoreCase) &&
            !path.StartsWith("/Account/AccessDenied", StringComparison.OrdinalIgnoreCase) &&
            !path.StartsWith("/css", StringComparison.OrdinalIgnoreCase) &&
            !path.StartsWith("/js", StringComparison.OrdinalIgnoreCase) &&
            !path.StartsWith("/lib", StringComparison.OrdinalIgnoreCase))
        {
            bool isAuthorized = true;
            if (port == 5001 && !context.User.IsInRole(SmartAttendance.Core.Entities.UserRoles.Admin)) isAuthorized = false;
            else if (port == 5002 && !context.User.IsInRole(SmartAttendance.Core.Entities.UserRoles.Teacher)) isAuthorized = false;
            else if (port == 5003 && !context.User.IsInRole(SmartAttendance.Core.Entities.UserRoles.Student)) isAuthorized = false;

            if (!isAuthorized)
            {
                context.Response.Redirect("/Account/AccessDenied");
                return;
            }
        }
    }
    await next();
});

// Swagger UI Middleware
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Smart University Management System API v1");
    c.RoutePrefix = "swagger"; // Available at /swagger
});

// Route mapping
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

public partial class Program { }
