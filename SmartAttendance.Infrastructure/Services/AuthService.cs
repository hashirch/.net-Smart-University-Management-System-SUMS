using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using SmartAttendance.Core.DTOs;
using SmartAttendance.Core.Entities;
using SmartAttendance.Core.Interfaces;

namespace SmartAttendance.Infrastructure.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IConfiguration _configuration;

        public AuthService(IUnitOfWork unitOfWork, IConfiguration configuration)
        {
            _unitOfWork = unitOfWork;
            _configuration = configuration;
        }

        public async Task<LoginResponse?> LoginAsync(LoginRequest request)
        {
            var users = await _unitOfWork.Users.FindAsync(u => u.Email == request.Email);
            var user = users.FirstOrDefault();

            if (user == null || !user.IsActive || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            {
                return null;
            }

            // Get role
            var role = await _unitOfWork.Roles.GetByIdAsync(user.RoleId);
            string roleName = role?.Name ?? UserRoles.Student;

            var (token, expiration) = GenerateJwtToken(user, roleName);
            var refreshToken = GenerateRefreshToken();

            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(7);
            user.UpdatedAt = DateTime.UtcNow;

            _unitOfWork.Users.Update(user);
            await _unitOfWork.CompleteAsync();

            return new LoginResponse
            {
                Token = token,
                RefreshToken = refreshToken,
                Expiration = expiration,
                UserId = user.Id,
                Email = user.Email,
                FullName = user.FullName,
                Role = roleName
            };
        }

        public async Task<LoginResponse?> RefreshTokenAsync(TokenRequest request)
        {
            var principal = GetPrincipalFromExpiredToken(request.Token);
            if (principal == null) return null;

            string email = principal.FindFirst(ClaimTypes.Email)?.Value ?? "";
            var users = await _unitOfWork.Users.FindAsync(u => u.Email == email);
            var user = users.FirstOrDefault();

            if (user == null || user.RefreshToken != request.RefreshToken || user.RefreshTokenExpiry <= DateTime.UtcNow)
            {
                return null;
            }

            var role = await _unitOfWork.Roles.GetByIdAsync(user.RoleId);
            string roleName = role?.Name ?? UserRoles.Student;

            var (newToken, expiration) = GenerateJwtToken(user, roleName);
            var newRefreshToken = GenerateRefreshToken();

            user.RefreshToken = newRefreshToken;
            user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(7);
            user.UpdatedAt = DateTime.UtcNow;

            _unitOfWork.Users.Update(user);
            await _unitOfWork.CompleteAsync();

            return new LoginResponse
            {
                Token = newToken,
                RefreshToken = newRefreshToken,
                Expiration = expiration,
                UserId = user.Id,
                Email = user.Email,
                FullName = user.FullName,
                Role = roleName
            };
        }

        public async Task<bool> RevokeTokenAsync(string email)
        {
            var users = await _unitOfWork.Users.FindAsync(u => u.Email == email);
            var user = users.FirstOrDefault();
            if (user == null) return false;

            user.RefreshToken = null;
            user.RefreshTokenExpiry = null;
            user.UpdatedAt = DateTime.UtcNow;

            _unitOfWork.Users.Update(user);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> RegisterStudentAsync(RegisterStudentRequest request)
        {
            // Check existing
            var existingUsers = await _unitOfWork.Users.FindAsync(u => u.Email == request.Email);
            if (existingUsers.Any()) return false;

            var existingStudents = await _unitOfWork.Students.FindAsync(s => s.RollNumber == request.RollNumber);
            if (existingStudents.Any()) return false;

            // Get Student Role
            var roles = await _unitOfWork.Roles.FindAsync(r => r.Name == UserRoles.Student);
            var studentRole = roles.FirstOrDefault();
            if (studentRole == null) return false;

            // Create User
            var user = new User
            {
                Email = request.Email,
                FullName = $"{request.FirstName} {request.LastName}",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                Phone = request.Phone,
                RoleId = studentRole.Id,
                IsActive = true
            };

            await _unitOfWork.Users.AddAsync(user);
            await _unitOfWork.CompleteAsync(); // Saves user and populates user.Id

            // Create Student
            var student = new Student
            {
                StudentId = user.Id,
                RollNumber = request.RollNumber,
                Semester = request.Semester,
                ProgramId = request.ProgramId,
                DepartmentId = request.DepartmentId
            };

            await _unitOfWork.Students.AddAsync(student);
            return await _unitOfWork.CompleteAsync() > 0;
        }

        public async Task<bool> RegisterTeacherAsync(RegisterTeacherRequest request)
        {
            // Check existing
            var existingUsers = await _unitOfWork.Users.FindAsync(u => u.Email == request.Email);
            if (existingUsers.Any()) return false;

            // Get Teacher Role
            var roles = await _unitOfWork.Roles.FindAsync(r => r.Name == UserRoles.Teacher);
            var teacherRole = roles.FirstOrDefault();
            if (teacherRole == null) return false;

            // Create User
            var user = new User
            {
                Email = request.Email,
                FullName = request.Name,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                Phone = request.Phone,
                RoleId = teacherRole.Id,
                IsActive = true
            };

            await _unitOfWork.Users.AddAsync(user);
            await _unitOfWork.CompleteAsync(); // Populates user.Id

            // Create Teacher
            var teacher = new Teacher
            {
                TeacherId = user.Id,
                DepartmentId = request.DepartmentId
            };

            await _unitOfWork.Teachers.AddAsync(teacher);
            return await _unitOfWork.CompleteAsync() > 0;
        }

        public async Task<bool> ChangePasswordAsync(ChangePasswordRequest request)
        {
            var users = await _unitOfWork.Users.FindAsync(u => u.Email == request.Email);
            var user = users.FirstOrDefault();
            if (user == null) return false;

            if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
                return false;

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
            user.UpdatedAt = DateTime.UtcNow;

            _unitOfWork.Users.Update(user);
            return await _unitOfWork.CompleteAsync() > 0;
        }

        public async Task<bool> ForgotPasswordAsync(ForgotPasswordRequest request)
        {
            // For demo/production reset token: In production send email with reset link.
            // Here we verify user exists.
            var users = await _unitOfWork.Users.FindAsync(u => u.Email == request.Email);
            return users.Any();
        }

        public async Task<bool> ResetPasswordAsync(ResetPasswordRequest request)
        {
            var users = await _unitOfWork.Users.FindAsync(u => u.Email == request.Email);
            var user = users.FirstOrDefault();
            if (user == null) return false;

            // Simple validation: check if token matches email or is a valid dummy reset token
            if (request.Token != "RESET123") 
                return false;

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
            user.UpdatedAt = DateTime.UtcNow;

            _unitOfWork.Users.Update(user);
            return await _unitOfWork.CompleteAsync() > 0;
        }

        private (string token, DateTime expiration) GenerateJwtToken(User user, string roleName)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
                _configuration["Jwt:Secret"] ?? "SuperSecretKeyEnsureToChangeThisInProduction123!"));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var expiration = DateTime.UtcNow.AddMinutes(double.Parse(_configuration["Jwt:ExpiryMinutes"] ?? "60"));

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Role, roleName)
            };

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"] ?? "SmartAttendance",
                audience: _configuration["Jwt:Audience"] ?? "SmartAttendanceWeb",
                claims: claims,
                expires: expiration,
                signingCredentials: creds
            );

            return (new JwtSecurityTokenHandler().WriteToken(token), expiration);
        }

        private string GenerateRefreshToken()
        {
            var randomNumber = new byte[64];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomNumber);
            return Convert.ToBase64String(randomNumber);
        }

        private ClaimsPrincipal? GetPrincipalFromExpiredToken(string token)
        {
            try
            {
                var tokenValidationParameters = new TokenValidationParameters
                {
                    ValidateAudience = false,
                    ValidateIssuer = false,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
                        _configuration["Jwt:Secret"] ?? "SuperSecretKeyEnsureToChangeThisInProduction123!")),
                    ValidateLifetime = false // important to retrieve expired tokens details
                };

                var tokenHandler = new JwtSecurityTokenHandler();
                var principal = tokenHandler.ValidateToken(token, tokenValidationParameters, out SecurityToken securityToken);
                if (securityToken is not JwtSecurityToken jwtSecurityToken || 
                    !jwtSecurityToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
                {
                    return null;
                }

                return principal;
            }
            catch
            {
                return null;
            }
        }
    }
}
