using System;
using System.Linq;
using System.Threading.Tasks;
using SmartAttendance.Core.Entities;

namespace SmartAttendance.Infrastructure.Data
{
    public static class DbInitializer
    {
        public static async Task SeedAsync(ApplicationDbContext context)
        {
            context.Database.EnsureCreated();

            // 1. Seed Roles
            if (!context.Roles.Any())
            {
                var roles = new[]
                {
                    new Role { Id = 1, Name = UserRoles.Admin },
                    new Role { Id = 2, Name = UserRoles.Teacher },
                    new Role { Id = 3, Name = UserRoles.Student }
                };
                await context.Roles.AddRangeAsync(roles);
                await context.SaveChangesAsync();
            }

            // 2. Seed Departments
            if (!context.Departments.Any())
            {
                var depts = new[]
                {
                    new Department { DepartmentName = "Computer Science", DepartmentCode = "CS", Description = "Department of Computer Science & IT" },
                    new Department { DepartmentName = "Electrical Engineering", DepartmentCode = "EE", Description = "Department of Electrical Engineering" }
                };
                await context.Departments.AddRangeAsync(depts);
                await context.SaveChangesAsync();
            }

            // 3. Seed Programs
            if (!context.Programs.Any())
            {
                var csDept = context.Departments.First(d => d.DepartmentCode == "CS");
                var eeDept = context.Departments.First(d => d.DepartmentCode == "EE");

                var progs = new[]
                {
                    new Program { ProgramName = "BS Computer Science", Duration = 4, DepartmentId = csDept.DepartmentId },
                    new Program { ProgramName = "BS Information Technology", Duration = 4, DepartmentId = csDept.DepartmentId },
                    new Program { ProgramName = "BS Electrical Engineering", Duration = 4, DepartmentId = eeDept.DepartmentId }
                };
                await context.Programs.AddRangeAsync(progs);
                await context.SaveChangesAsync();
            }

            // 4. Seed Admin User
            if (!context.Users.Any(u => u.Email == "admin@smartattendance.com"))
            {
                var adminUser = new User
                {
                    Email = "admin@smartattendance.com",
                    FullName = "System Administrator",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                    Phone = "+1234567890",
                    RoleId = 1,
                    IsActive = true
                };
                await context.Users.AddAsync(adminUser);
                await context.SaveChangesAsync();
            }

            // 5. Seed Teachers
            if (!context.Teachers.Any())
            {
                var csDept = context.Departments.First(d => d.DepartmentCode == "CS");

                // Teacher 1
                var teacherUser1 = new User
                {
                    Email = "teacher@smartattendance.com",
                    FullName = "Dr. John Smith",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Teacher@123"),
                    Phone = "+1987654321",
                    RoleId = 2,
                    IsActive = true
                };
                await context.Users.AddAsync(teacherUser1);
                await context.SaveChangesAsync();

                var teacher1 = new Teacher
                {
                    TeacherId = teacherUser1.Id,
                    DepartmentId = csDept.DepartmentId
                };
                await context.Teachers.AddAsync(teacher1);

                // Teacher 2
                var teacherUser2 = new User
                {
                    Email = "teacher2@smartattendance.com",
                    FullName = "Prof. Alice Johnson",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Teacher@123"),
                    Phone = "+1987654322",
                    RoleId = 2,
                    IsActive = true
                };
                await context.Users.AddAsync(teacherUser2);
                await context.SaveChangesAsync();

                var teacher2 = new Teacher
                {
                    TeacherId = teacherUser2.Id,
                    DepartmentId = csDept.DepartmentId
                };
                await context.Teachers.AddAsync(teacher2);
                await context.SaveChangesAsync();
            }

            // 6. Seed Students
            if (!context.Students.Any())
            {
                var csDept = context.Departments.First(d => d.DepartmentCode == "CS");
                var bscsProg = context.Programs.First(p => p.ProgramName == "BS Computer Science");

                var studentNames = new[]
                {
                    ("student@smartattendance.com", "Alex", "Carter", "CS-2023-001"),
                    ("student2@smartattendance.com", "Bella", "Davis", "CS-2023-002"),
                    ("student3@smartattendance.com", "Charles", "Miller", "CS-2023-003"),
                    ("student4@smartattendance.com", "Diana", "Wilson", "CS-2023-004"),
                    ("student5@smartattendance.com", "Ethan", "Taylor", "CS-2023-005")
                };

                foreach (var s in studentNames)
                {
                    var user = new User
                    {
                        Email = s.Item1,
                        FullName = $"{s.Item2} {s.Item3}",
                        PasswordHash = BCrypt.Net.BCrypt.HashPassword("Student@123"),
                        Phone = "+1555000111",
                        RoleId = 3,
                        IsActive = true
                    };
                    await context.Users.AddAsync(user);
                    await context.SaveChangesAsync();

                    var student = new Student
                    {
                        StudentId = user.Id,
                        RollNumber = s.Item4,
                        Semester = 4,
                        ProgramId = bscsProg.ProgramId,
                        DepartmentId = csDept.DepartmentId,
                        Address = "123 University Ave, Sector H-12, Islamabad",
                        EmergencyContactName = "John Doe Sr.",
                        EmergencyContactPhone = "+1555999888",
                        BioDataVerified = (s.Item1 == "student@smartattendance.com"),
                        AdvisorId = context.Teachers.FirstOrDefault()?.TeacherId
                    };
                    await context.Students.AddAsync(student);
                }
                await context.SaveChangesAsync();
            }

            // 7. Seed Courses
            if (!context.Courses.Any())
            {
                var teacher1 = context.Teachers.First();
                var teacher2 = context.Teachers.Skip(1).First();

                var courses = new[]
                {
                    new Course { CourseCode = "CS-201", CourseName = "Object Oriented Programming", CreditHours = 4, TeacherId = teacher1.TeacherId, Semester = 4, Capacity = 40, ScheduleDay = "Monday", ScheduleTime = "09:00 AM - 10:30 AM" },
                    new Course { CourseCode = "CS-202", CourseName = "Database Systems", CreditHours = 4, TeacherId = teacher1.TeacherId, Semester = 4, Capacity = 40, ScheduleDay = "Wednesday", ScheduleTime = "09:00 AM - 10:30 AM" },
                    new Course { CourseCode = "CS-203", CourseName = "Software Engineering", CreditHours = 3, TeacherId = teacher2.TeacherId, Semester = 4, Capacity = 40, ScheduleDay = "Tuesday", ScheduleTime = "11:00 AM - 12:30 PM" },
                    new Course { CourseCode = "CS-204", CourseName = "Computer Networks", CreditHours = 3, TeacherId = null, Semester = 4, Capacity = 2, ScheduleDay = "Thursday", ScheduleTime = "11:00 AM - 12:30 PM" }
                };
                await context.Courses.AddRangeAsync(courses);
                await context.SaveChangesAsync();
            }

            // 8. Seed Enrollments
            if (!context.Enrollments.Any())
            {
                var students = context.Students.ToList();
                var courses = context.Courses.ToList();
                string?[] grades = { "A", "B+", "B", "C+", "C", "D", "F", null };
                int gradeIndex = 0;

                foreach (var c in courses)
                {
                    foreach (var s in students)
                    {
                        string? assignedGrade = grades[gradeIndex % grades.Length];
                        gradeIndex++;

                        await context.Enrollments.AddAsync(new Enrollment
                        {
                            StudentId = s.StudentId,
                            CourseId = c.CourseId,
                            Grade = assignedGrade
                        });
                    }
                }
                await context.SaveChangesAsync();
            }

            // 9. Seed SmtpSettings
            if (!context.SmtpSettings.Any())
            {
                await context.SmtpSettings.AddAsync(new SmtpSettings
                {
                    Server = "smtp.gmail.com",
                    Port = 587,
                    SenderName = "Smart University Management System",
                    SenderEmail = "noreply@smartattendance.com",
                    Username = "",
                    Password = "",
                    EnableSsl = true
                });
                await context.SaveChangesAsync();
            }

            // 10. Seed Academic elements
            if (!context.ProgramRequirements.Any())
            {
                var csProg = context.Programs.First(p => p.ProgramName == "BS Computer Science");
                await context.ProgramRequirements.AddRangeAsync(new[]
                {
                    new ProgramRequirement { ProgramId = csProg.ProgramId, CourseCode = "CS-101", CourseName = "Introduction to Computing", CreditHours = 3, IsRequired = true },
                    new ProgramRequirement { ProgramId = csProg.ProgramId, CourseCode = "CS-102", CourseName = "Programming Fundamentals", CreditHours = 4, IsRequired = true },
                    new ProgramRequirement { ProgramId = csProg.ProgramId, CourseCode = "CS-201", CourseName = "Object Oriented Programming", CreditHours = 4, IsRequired = true },
                    new ProgramRequirement { ProgramId = csProg.ProgramId, CourseCode = "CS-202", CourseName = "Database Systems", CreditHours = 4, IsRequired = true },
                    new ProgramRequirement { ProgramId = csProg.ProgramId, CourseCode = "CS-203", CourseName = "Software Engineering", CreditHours = 3, IsRequired = true },
                    new ProgramRequirement { ProgramId = csProg.ProgramId, CourseCode = "CS-204", CourseName = "Computer Networks", CreditHours = 3, IsRequired = true },
                    new ProgramRequirement { ProgramId = csProg.ProgramId, CourseCode = "HU-101", CourseName = "Islamic Studies", CreditHours = 2, IsRequired = false }
                });
                await context.SaveChangesAsync();
            }

            var alexStudent = context.Students.FirstOrDefault(s => s.RollNumber == "CS-2023-001");
            if (alexStudent != null)
            {
                var teacher1 = context.Teachers.First();

                if (!context.FeeChallans.Any(f => f.StudentId == alexStudent.StudentId))
                {
                    await context.FeeChallans.AddRangeAsync(new[]
                    {
                        new FeeChallan { StudentId = alexStudent.StudentId, Semester = 4, DueDate = DateTime.Today.AddDays(15), Amount = 75000, Status = "Unpaid", Description = "Tuition Fee Fall 2026", CreatedAt = DateTime.UtcNow },
                        new FeeChallan { StudentId = alexStudent.StudentId, Semester = 4, DueDate = DateTime.Today.AddDays(-30), Amount = 15000, Status = "Paid", Description = "Hostel Fee Fall 2026", CreatedAt = DateTime.UtcNow }
                    });
                }

                if (!context.HostelApplications.Any(h => h.StudentId == alexStudent.StudentId))
                {
                    await context.HostelApplications.AddAsync(new HostelApplication
                    {
                        StudentId = alexStudent.StudentId,
                        HostelName = "Jinnah Hall",
                        RoomType = "Double",
                        Preferences = "Near entrance, non-smoking room",
                        Status = "Approved",
                        RoomNumber = "A-102",
                        ApplicationDate = DateTime.UtcNow.AddDays(-10)
                    });
                }

                if (!context.StudentPetitions.Any(p => p.StudentId == alexStudent.StudentId))
                {
                    await context.StudentPetitions.AddAsync(new StudentPetition
                    {
                        StudentId = alexStudent.StudentId,
                        PetitionType = "CourseWithdrawal",
                        Details = "Withdrawal from CS-202 Database Systems due to medical reasons",
                        Status = "Pending",
                        Comments = null,
                        CreatedAt = DateTime.UtcNow.AddDays(-2)
                    });
                }

                if (!context.AdvisingRecommendations.Any(r => r.StudentId == alexStudent.StudentId))
                {
                    await context.AdvisingRecommendations.AddAsync(new AdvisingRecommendation
                    {
                        StudentId = alexStudent.StudentId,
                        TeacherId = teacher1.TeacherId,
                        RecommendedCourses = "CS-203,CS-204",
                        Notes = "Make sure to complete Networks and Software Engineering in Semester 4. Keep your attendance above 75%.",
                        CreatedAt = DateTime.UtcNow.AddDays(-5)
                    });
                }

                await context.SaveChangesAsync();
            }
        }
    }
}
