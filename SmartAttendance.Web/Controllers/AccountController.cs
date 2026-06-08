using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartAttendance.Core.DTOs;
using SmartAttendance.Core.Entities;
using SmartAttendance.Core.Interfaces;

namespace SmartAttendance.Web.Controllers
{
    public class AccountController : Controller
    {
        private readonly IAuthService _authService;
        private readonly IUnitOfWork _unitOfWork;

        public AccountController(IAuthService authService, IUnitOfWork unitOfWork)
        {
            _authService = authService;
            _unitOfWork = unitOfWork;
        }

        [HttpGet]
        public IActionResult Login()
        {
            int port = HttpContext.Request.Host.Port ?? HttpContext.Connection.LocalPort;
            if (port != 5001 && port != 5002 && port != 5003)
            {
                return RedirectToAction("Index", "Home");
            }

            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                return RedirectToDashboard();
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginRequest request)
        {
            if (!ModelState.IsValid)
            {
                return View(request);
            }

            var response = await _authService.LoginAsync(request);
            if (response == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid email or password.");
                return View(request);
            }

            // Enforce port role restriction
            int port = HttpContext.Request.Host.Port ?? HttpContext.Connection.LocalPort;
            if (port == 5001 && response.Role != UserRoles.Admin)
            {
                ModelState.AddModelError(string.Empty, "This portal is reserved for Administrators only.");
                return View(request);
            }
            if (port == 5002 && response.Role != UserRoles.Teacher)
            {
                ModelState.AddModelError(string.Empty, "This portal is reserved for Instructors only.");
                return View(request);
            }
            if (port == 5003 && response.Role != UserRoles.Student)
            {
                ModelState.AddModelError(string.Empty, "This portal is reserved for Students only.");
                return View(request);
            }

            // SignIn using Cookie authentication for MVC UI
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, response.UserId.ToString()),
                new Claim(ClaimTypes.Email, response.Email),
                new Claim(ClaimTypes.Name, response.FullName),
                new Claim(ClaimTypes.Role, response.Role)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = response.Expiration
            });

            return RedirectToDashboard(response.Role);
        }

        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                string email = User.FindFirst(ClaimTypes.Email)?.Value ?? "";
                await _authService.RevokeTokenAsync(email);
            }

            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        [HttpGet]
        [Authorize]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
        {
            request.Email = User.FindFirst(ClaimTypes.Email)?.Value ?? "";

            if (!ModelState.IsValid)
            {
                return View(request);
            }

            var success = await _authService.ChangePasswordAsync(request);
            if (success)
            {
                TempData["SuccessMessage"] = "Password updated successfully.";
                return RedirectToDashboard();
            }

            ModelState.AddModelError(string.Empty, "Failed to update password. Please verify current password.");
            return View(request);
        }

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request)
        {
            if (!ModelState.IsValid)
            {
                return View(request);
            }

            var exists = await _authService.ForgotPasswordAsync(request);
            if (exists)
            {
                // In demo, we display the token directly to the user for easy testing!
                TempData["InfoMessage"] = "A password reset code was generated: RESET123";
                return RedirectToAction(nameof(ResetPassword), new { email = request.Email });
            }

            ModelState.AddModelError(string.Empty, "Email address not found.");
            return View(request);
        }

        [HttpGet]
        public IActionResult ResetPassword(string email)
        {
            return View(new ResetPasswordRequest { Email = email });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordRequest request)
        {
            if (!ModelState.IsValid)
            {
                return View(request);
            }

            var success = await _authService.ResetPasswordAsync(request);
            if (success)
            {
                TempData["SuccessMessage"] = "Password has been reset successfully. You can now login.";
                return RedirectToAction(nameof(Login));
            }

            ModelState.AddModelError(string.Empty, "Failed to reset password. Verify your code and email.");
            return View(request);
        }

        private IActionResult RedirectToDashboard(string? roleOverride = null)
        {
            string role = roleOverride ?? (User.FindFirst(ClaimTypes.Role)?.Value ?? "");
            if (role == UserRoles.Admin)
            {
                return RedirectToAction("Dashboard", "Admin");
            }
            if (role == UserRoles.Teacher)
            {
                return RedirectToAction("Dashboard", "Teacher");
            }
            if (role == UserRoles.Student)
            {
                return RedirectToAction("Dashboard", "Student");
            }

            return RedirectToAction(nameof(Login));
        }
    }
}
