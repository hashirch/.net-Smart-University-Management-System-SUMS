using System;
using System.Threading.Tasks;
using SmartAttendance.Core.Entities;
using SmartAttendance.Core.Interfaces;
using SmartAttendance.Infrastructure.Data;

namespace SmartAttendance.Infrastructure.Repositories
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _context;

        public UnitOfWork(ApplicationDbContext context)
        {
            _context = context;
            Users = new Repository<User>(_context);
            Roles = new Repository<Role>(_context);
            Departments = new Repository<Department>(_context);
            Programs = new Repository<Program>(_context);
            Students = new Repository<Student>(_context);
            Teachers = new Repository<Teacher>(_context);
            Courses = new Repository<Course>(_context);
            Enrollments = new Repository<Enrollment>(_context);
            AttendanceSessions = new Repository<AttendanceSession>(_context);
            AttendanceRecords = new Repository<AttendanceRecord>(_context);
            EmailLogs = new Repository<EmailLog>(_context);
            AuditLogs = new Repository<AuditLog>(_context);
            SmtpSettings = new Repository<SmtpSettings>(_context);
        }

        public IRepository<User> Users { get; }
        public IRepository<Role> Roles { get; }
        public IRepository<Department> Departments { get; }
        public IRepository<Program> Programs { get; }
        public IRepository<Student> Students { get; }
        public IRepository<Teacher> Teachers { get; }
        public IRepository<Course> Courses { get; }
        public IRepository<Enrollment> Enrollments { get; }
        public IRepository<AttendanceSession> AttendanceSessions { get; }
        public IRepository<AttendanceRecord> AttendanceRecords { get; }
        public IRepository<EmailLog> EmailLogs { get; }
        public IRepository<AuditLog> AuditLogs { get; }
        public IRepository<SmtpSettings> SmtpSettings { get; }

        public async Task<int> CompleteAsync()
        {
            return await _context.SaveChangesAsync();
        }

        public void Dispose()
        {
            _context.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}
