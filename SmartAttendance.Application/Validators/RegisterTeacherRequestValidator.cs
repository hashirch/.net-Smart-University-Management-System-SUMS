using FluentValidation;
using SmartAttendance.Core.DTOs;

namespace SmartAttendance.Application.Validators
{
    public class RegisterTeacherRequestValidator : AbstractValidator<RegisterTeacherRequest>
    {
        public RegisterTeacherRequestValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Name is required.")
                .MaximumLength(100).WithMessage("Name cannot exceed 100 characters.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email is required.")
                .EmailAddress().WithMessage("A valid email address is required.");

            RuleFor(x => x.Phone)
                .NotEmpty().WithMessage("Phone number is required.")
                .Matches(@"^\+?[0-9\-\s]{10,15}$").WithMessage("A valid phone number is required.");

            RuleFor(x => x.DepartmentId)
                .GreaterThan(0).WithMessage("Please select a department.");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Password is required.")
                .MinimumLength(6).WithMessage("Password must be at least 6 characters long.");
        }
    }
}
