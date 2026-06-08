using System.Threading.Tasks;
using SmartAttendance.Core.DTOs;

namespace SmartAttendance.Core.Interfaces
{
    public interface IAuthService
    {
        Task<LoginResponse?> LoginAsync(LoginRequest request);
        Task<LoginResponse?> RefreshTokenAsync(TokenRequest request);
        Task<bool> RevokeTokenAsync(string email);
        Task<bool> RegisterStudentAsync(RegisterStudentRequest request);
        Task<bool> RegisterTeacherAsync(RegisterTeacherRequest request);
        Task<bool> ChangePasswordAsync(ChangePasswordRequest request);
        Task<bool> ForgotPasswordAsync(ForgotPasswordRequest request);
        Task<bool> ResetPasswordAsync(ResetPasswordRequest request);
    }
}
