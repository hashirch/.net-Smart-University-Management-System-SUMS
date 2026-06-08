using System;
using System.Linq;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartAttendance.Infrastructure.Data;

namespace SmartAttendance.Tests
{
    public class CustomWebApplicationFactory<TProgram> : WebApplicationFactory<TProgram> where TProgram : class
    {
        private SqliteConnection? _connection;

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureServices(services =>
            {
                // Remove the app's db context registration
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));

                if (descriptor != null)
                {
                    services.Remove(descriptor);
                }

                // Create database connection
                _connection = new SqliteConnection("Filename=:memory:");
                _connection.Open();

                // Add DbContext
                services.AddDbContext<ApplicationDbContext>(options =>
                {
                    options.UseSqlite(_connection);
                });

                var sp = services.BuildServiceProvider();

                using (var scope = sp.CreateScope())
                {
                    var scopedServices = scope.ServiceProvider;
                    var db = scopedServices.GetRequiredService<ApplicationDbContext>();

                    db.Database.EnsureCreated();

                    SeedIntegrationTestData(db);
                }
            });
        }

        private void SeedIntegrationTestData(ApplicationDbContext db)
        {
            // Seed roles if not exists
            if (!db.Roles.Any())
            {
                db.Roles.AddRange(new[]
                {
                    new Core.Entities.Role { Id = 1, Name = Core.Entities.UserRoles.Admin },
                    new Core.Entities.Role { Id = 2, Name = Core.Entities.UserRoles.Teacher },
                    new Core.Entities.Role { Id = 3, Name = Core.Entities.UserRoles.Student }
                });
                db.SaveChanges();
            }

            // Seed SMTP
            if (!db.SmtpSettings.Any())
            {
                db.SmtpSettings.Add(new Core.Entities.SmtpSettings
                {
                    Server = "localhost",
                    Port = 25,
                    SenderName = "Integration Test System",
                    SenderEmail = "integration@test.com",
                    Username = "",
                    Password = "",
                    EnableSsl = false
                });
                db.SaveChanges();
            }

            // Seed Departments & Programs
            var dept = new Core.Entities.Department { DepartmentId = 1, DepartmentCode = "SE", DepartmentName = "Software Engineering" };
            db.Departments.Add(dept);
            db.SaveChanges();

            var prog = new Core.Entities.Program { ProgramId = 1, ProgramName = "BSSE", Duration = 4, DepartmentId = 1 };
            db.Programs.Add(prog);
            db.SaveChanges();

            // Seed Users
            var adminUser = new Core.Entities.User
            {
                Id = 101,
                Email = "admin@integration.com",
                FullName = "System Admin",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                RoleId = 1,
                IsActive = true
            };
            db.Users.Add(adminUser);

            var teacherUser = new Core.Entities.User
            {
                Id = 102,
                Email = "teacher@integration.com",
                FullName = "Dr. Alice",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Teacher@123"),
                RoleId = 2,
                IsActive = true
            };
            db.Users.Add(teacherUser);

            var teacherEntity = new Core.Entities.Teacher
            {
                TeacherId = 102,
                DepartmentId = 1
            };
            db.Teachers.Add(teacherEntity);

            var studentUser = new Core.Entities.User
            {
                Id = 103,
                Email = "student@integration.com",
                FullName = "Bob Smith",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Student@123"),
                RoleId = 3,
                IsActive = true
            };
            db.Users.Add(studentUser);

            var studentEntity = new Core.Entities.Student
            {
                StudentId = 103,
                RollNumber = "SE-2023-05",
                ProgramId = 1,
                DepartmentId = 1,
                Semester = 4
            };
            db.Students.Add(studentEntity);

            db.SaveChanges();

            // Seed Course
            var course = new Core.Entities.Course
            {
                CourseId = 10,
                CourseCode = "SE-302",
                CourseName = "Software Quality Engineering",
                CreditHours = 3,
                Semester = 4,
                TeacherId = 102
            };
            db.Courses.Add(course);
            db.SaveChanges();

            // Seed Enrollment
            var enrollment = new Core.Entities.Enrollment
            {
                StudentId = 103,
                CourseId = 10
            };
            db.Enrollments.Add(enrollment);
            db.SaveChanges();
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                _connection?.Dispose();
            }
        }
    }
}
