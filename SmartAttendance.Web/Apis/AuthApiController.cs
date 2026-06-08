using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using SmartAttendance.Core.DTOs;
using SmartAttendance.Core.Interfaces;

namespace SmartAttendance.Web.Apis
{
    [ApiController]
    [Route("api/auth")]
    public class AuthApiController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthApiController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var response = await _authService.LoginAsync(request);
            if (response == null) return Unauthorized(new { message = "Invalid email or password." });

            return Ok(response);
        }

        [HttpPost("refresh")]
        public async Task<IActionResult> RefreshToken([FromBody] TokenRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var response = await _authService.RefreshTokenAsync(request);
            if (response == null) return BadRequest(new { message = "Invalid/expired refresh token." });

            return Ok(response);
        }

        [HttpPost("register-student")]
        public async Task<IActionResult> RegisterStudent([FromBody] RegisterStudentRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var result = await _authService.RegisterStudentAsync(request);
            if (!result) return BadRequest(new { message = "Roll number or email already exists." });

            return Ok(new { message = "Student registered successfully." });
        }

        [HttpPost("register-teacher")]
        public async Task<IActionResult> RegisterTeacher([FromBody] RegisterTeacherRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var result = await _authService.RegisterTeacherAsync(request);
            if (!result) return BadRequest(new { message = "Email already exists." });

            return Ok(new { message = "Teacher registered successfully." });
        }
    }
}
