using System;
using System.Threading.Tasks;
using SmartAttendance.Core.Entities;

namespace SmartAttendance.Core.Interfaces
{
    public interface IUnitOfWork : IDisposable
    {
        IRepository<User> Users { get; }
        IRepository<Role> Roles { get; }
        IRepository<Department> Departments { get; }
        IRepository<Program> Programs { get; }
        IRepository<Student> Students { get; }
        IRepository<Teacher> Teachers { get; }
        IRepository<Course> Courses { get; }
        IRepository<Enrollment> Enrollments { get; }
        IRepository<AttendanceSession> AttendanceSessions { get; }
        IRepository<AttendanceRecord> AttendanceRecords { get; }
        IRepository<EmailLog> EmailLogs { get; }
        IRepository<AuditLog> AuditLogs { get; }
        IRepository<SmtpSettings> SmtpSettings { get; }
        Task<int> CompleteAsync();
    }
}
