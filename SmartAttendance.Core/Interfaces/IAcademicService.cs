using System.Collections.Generic;
using System.Threading.Tasks;
using SmartAttendance.Core.DTOs;
using SmartAttendance.Core.Entities;

namespace SmartAttendance.Core.Interfaces
{
    public interface IAcademicService
    {
        Task<StudentTranscriptDto> GetStudentTranscriptAsync(int studentId);
        Task<List<AvailableCourseDto>> GetAvailableCoursesForEnrollmentAsync(int studentId);
        Task<bool> EnrollInCourseAsync(int studentId, int courseId);
        Task<List<GradeSubmissionDto>> GetCourseEnrollmentGradesAsync(int courseId);
        Task<bool> SubmitCourseGradesAsync(int courseId, SubmitGradesRequest request);

        // Waitlist and Dropping
        Task<bool> WaitlistCourseAsync(int studentId, int courseId);
        Task<bool> DropCourseAsync(int studentId, int courseId);

        // Timetable and Requirements
        Task<List<ProgramRequirement>> GetProgramRequirementsAsync(int studentId);
        Task<List<Course>> GetStudentScheduleAsync(int studentId);

        // Hostel & Residence Management
        Task<List<HostelApplication>> GetHostelApplicationsAsync(int studentId);
        Task<bool> SubmitHostelApplicationAsync(HostelApplication app);
        Task<List<HostelApplication>> GetAllHostelApplicationsAsync();
        Task<bool> UpdateHostelApplicationStatusAsync(int id, string status, string? roomNumber);

        // Finance
        Task<List<FeeChallan>> GetFeeChallansAsync(int studentId);
        Task<bool> SubmitFinancialAidAsync(FinancialAidApplication app);
        Task<List<FeeChallan>> GetAllFeeChallansAsync();
        Task<bool> RecordPaymentAsync(int challanId);
        Task<List<FinancialAidApplication>> GetAllFinancialAidApplicationsAsync();
        Task<bool> UpdateFinancialAidStatusAsync(int id, string status);

        // Petitions & Student Services
        Task<List<StudentPetition>> GetStudentPetitionsAsync(int studentId);
        Task<bool> SubmitPetitionAsync(StudentPetition petition);
        Task<List<StudentPetition>> GetPendingPetitionsForTeacherAsync(int teacherId);
        Task<bool> UpdatePetitionStatusAsync(int petitionId, string status, string? comments);

        // Advising
        Task<List<AdvisingRecommendation>> GetAdvisingRecommendationsAsync(int studentId);
        Task<bool> SubmitAdvisingRecommendationAsync(AdvisingRecommendation rec);

        // Self-Service Profile Update
        Task<bool> UpdateStudentProfileAsync(int studentId, string address, string emergencyName, string emergencyPhone, bool verifyBio);
    }
}
