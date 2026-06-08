using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SmartAttendance.Core.DTOs;
using SmartAttendance.Core.Entities;
using SmartAttendance.Infrastructure.Data;
using SmartAttendance.Infrastructure.Repositories;
using SmartAttendance.Infrastructure.Services;
using Xunit;

namespace SmartAttendance.Tests
{
    public class AcademicServiceTests
    {
        private ApplicationDbContext GetInMemoryContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            return new ApplicationDbContext(options);
        }

        [Fact]
        public async Task GetStudentTranscriptAsync_ShouldComputeCgpaCorrectly()
        {
            // Arrange
            using var context = GetInMemoryContext();
            var unitOfWork = new UnitOfWork(context);
            var service = new AcademicService(unitOfWork, context);

            // Seed Roles
            context.Roles.AddRange(new[]
            {
                new Role { Id = 1, Name = "Admin" },
                new Role { Id = 2, Name = "Teacher" },
                new Role { Id = 3, Name = "Student" }
            });

            // Seed Department and Program
            var dept = new Department { DepartmentId = 1, DepartmentCode = "CS", DepartmentName = "Computer Science" };
            context.Departments.Add(dept);

            var prog = new SmartAttendance.Core.Entities.Program { ProgramId = 1, ProgramName = "BSCS", DepartmentId = 1 };
            context.Programs.Add(prog);

            // Seed student
            var user = new User { Id = 1, FullName = "Test Student", Email = "student@test.com", PasswordHash = "hash", RoleId = 3 };
            var student = new Student { StudentId = 1, RollNumber = "ROLL-001", Semester = 1, ProgramId = 1, DepartmentId = 1 };
            context.Users.Add(user);
            context.Students.Add(student);

            // Seed courses
            var course1 = new Course { CourseId = 10, CourseCode = "CS-101", CourseName = "Course 1", CreditHours = 3, Semester = 1 };
            var course2 = new Course { CourseId = 20, CourseCode = "CS-102", CourseName = "Course 2", CreditHours = 4, Semester = 1 };
            var course3 = new Course { CourseId = 30, CourseCode = "CS-103", CourseName = "Course 3", CreditHours = 3, Semester = 1 };
            context.Courses.AddRange(course1, course2, course3);

            // Seed enrollments with grades
            context.Enrollments.Add(new Enrollment { StudentId = 1, CourseId = 10, Grade = "A" });       // GP = 4.0 * 3 = 12.0
            context.Enrollments.Add(new Enrollment { StudentId = 1, CourseId = 20, Grade = "B+" });      // GP = 3.5 * 4 = 14.0
            context.Enrollments.Add(new Enrollment { StudentId = 1, CourseId = 30, Grade = "F" });       // GP = 0.0 * 3 = 0.0
            await context.SaveChangesAsync();

            // Act
            var transcript = await service.GetStudentTranscriptAsync(1);

            // Assert
            Assert.NotNull(transcript);
            Assert.Equal("Test Student", transcript.StudentName);
            Assert.Equal("ROLL-001", transcript.RollNumber);
            Assert.Equal(3 + 4 + 3, transcript.TotalCreditsRegistered); // 10
            Assert.Equal(3 + 4, transcript.TotalCreditsEarned); // 7 (course 3 has F)
            
            // CGPA Calculation: (4.0 * 3 + 3.5 * 4 + 0.0 * 3) / 10 = (12 + 14) / 10 = 2.6
            Assert.Equal(2.6, transcript.CGPA);
        }

        [Fact]
        public async Task EnrollInCourseAsync_WithNewCourse_ShouldSucceed()
        {
            // Arrange
            using var context = GetInMemoryContext();
            var unitOfWork = new UnitOfWork(context);
            var service = new AcademicService(unitOfWork, context);
            context.Courses.Add(new Course { CourseId = 10, CourseCode = "CS-101", CourseName = "OOP", CreditHours = 4, Capacity = 40 });
            await context.SaveChangesAsync();

            // Act
            var result = await service.EnrollInCourseAsync(1, 10);

            // Assert
            Assert.True(result);
            var enrollment = await context.Enrollments.FirstOrDefaultAsync();
            Assert.NotNull(enrollment);
            Assert.Equal(1, enrollment.StudentId);
            Assert.Equal(10, enrollment.CourseId);
            Assert.Null(enrollment.Grade); // Should be In-Progress initially
        }

        [Fact]
        public async Task SubmitCourseGradesAsync_ShouldUpdateGradesCorrectly()
        {
            // Arrange
            using var context = GetInMemoryContext();
            var unitOfWork = new UnitOfWork(context);
            var service = new AcademicService(unitOfWork, context);

            context.Enrollments.Add(new Enrollment { StudentId = 1, CourseId = 10, Grade = null });
            context.Enrollments.Add(new Enrollment { StudentId = 2, CourseId = 10, Grade = "B" });
            await context.SaveChangesAsync();

            var request = new SubmitGradesRequest
            {
                Grades = new List<GradeSubmissionDto>
                {
                    new GradeSubmissionDto { StudentId = 1, Grade = "A" },
                    new GradeSubmissionDto { StudentId = 2, Grade = "In-Progress" }
                }
            };

            // Act
            var result = await service.SubmitCourseGradesAsync(10, request);

            // Assert
            Assert.True(result);
            var enrollment1 = await context.Enrollments.FirstOrDefaultAsync(e => e.StudentId == 1);
            var enrollment2 = await context.Enrollments.FirstOrDefaultAsync(e => e.StudentId == 2);
            
            Assert.Equal("A", enrollment1!.Grade);
            Assert.Null(enrollment2!.Grade); // "In-Progress" should translate to null
        }
    }
}
