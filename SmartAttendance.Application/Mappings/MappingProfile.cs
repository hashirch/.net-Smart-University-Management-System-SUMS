using AutoMapper;
using SmartAttendance.Core.DTOs;
using SmartAttendance.Core.Entities;

namespace SmartAttendance.Application.Mappings
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            // Department
            CreateMap<Department, DepartmentDto>().ReverseMap();

            // Program
            CreateMap<Program, ProgramDto>()
                .ForMember(dest => dest.DepartmentName, opt => opt.MapFrom(src => src.Department.DepartmentName))
                .ReverseMap();

            // Course
            CreateMap<Course, CourseDto>()
                .ForMember(dest => dest.TeacherName, opt => opt.MapFrom(src => src.Teacher != null ? src.Teacher.User.FullName : "Unassigned"))
                .ReverseMap();

            // Student
            CreateMap<Student, StudentDto>()
                .ForMember(dest => dest.FirstName, opt => opt.MapFrom(src => src.User.FullName.Contains(" ") ? src.User.FullName.Split(new[] { ' ' }, 2, System.StringSplitOptions.None)[0] : src.User.FullName))
                .ForMember(dest => dest.LastName, opt => opt.MapFrom(src => src.User.FullName.Contains(" ") ? src.User.FullName.Split(new[] { ' ' }, 2, System.StringSplitOptions.None)[1] : ""))
                .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.User.Email))
                .ForMember(dest => dest.Phone, opt => opt.MapFrom(src => src.User.Phone))
                .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => src.User.IsActive))
                .ForMember(dest => dest.ProgramName, opt => opt.MapFrom(src => src.Program.ProgramName))
                .ForMember(dest => dest.DepartmentName, opt => opt.MapFrom(src => src.Department.DepartmentName));

            // Teacher
            CreateMap<Teacher, TeacherDto>()
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.User.FullName))
                .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.User.Email))
                .ForMember(dest => dest.Phone, opt => opt.MapFrom(src => src.User.Phone))
                .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => src.User.IsActive))
                .ForMember(dest => dest.DepartmentName, opt => opt.MapFrom(src => src.Department.DepartmentName));

            // AttendanceSession
            CreateMap<AttendanceSession, SessionDto>()
                .ForMember(dest => dest.CourseCode, opt => opt.MapFrom(src => src.Course.CourseCode))
                .ForMember(dest => dest.CourseName, opt => opt.MapFrom(src => src.Course.CourseName))
                .ForMember(dest => dest.TeacherName, opt => opt.MapFrom(src => src.Teacher.User.FullName))
                .ReverseMap();

            // AttendanceRecord
            CreateMap<AttendanceRecord, AttendanceRecordDto>()
                .ForMember(dest => dest.StudentName, opt => opt.MapFrom(src => src.Student.User.FullName))
                .ForMember(dest => dest.RollNumber, opt => opt.MapFrom(src => src.Student.RollNumber))
                .ForMember(dest => dest.CourseId, opt => opt.MapFrom(src => src.Session.CourseId))
                .ForMember(dest => dest.CourseName, opt => opt.MapFrom(src => src.Session.Course.CourseName));
        }
    }
}
