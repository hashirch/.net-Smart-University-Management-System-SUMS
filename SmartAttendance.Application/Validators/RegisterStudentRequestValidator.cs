using FluentValidation;
using SmartAttendance.Core.DTOs;

namespace SmartAttendance.Application.Validators
{
    public class RegisterStudentRequestValidator : AbstractValidator<RegisterStudentRequest>
    {
        public RegisterStudentRequestValidator()
        {
            RuleFor(x => x.RollNumber)
                .NotEmpty().WithMessage("Roll number is required.")
                .Matches(@"^[a-zA-Z0-9\-]+$").WithMessage("Roll number must be alphanumeric.");

            RuleFor(x => x.FirstName)
                .NotEmpty().WithMessage("First name is required.")
                .MaximumLength(50).WithMessage("First name cannot exceed 50 characters.");

            RuleFor(x => x.LastName)
                .NotEmpty().WithMessage("Last name is required.")
                .MaximumLength(50).WithMessage("Last name cannot exceed 50 characters.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email is required.")
                .EmailAddress().WithMessage("A valid email address is required.");

            RuleFor(x => x.Phone)
                .NotEmpty().WithMessage("Phone number is required.")
                .Matches(@"^\+?[0-9\-\s]{10,15}$").WithMessage("A valid phone number is required.");

            RuleFor(x => x.Semester)
                .InclusiveBetween(1, 12).WithMessage("Semester must be between 1 and 12.");

            RuleFor(x => x.ProgramId)
                .GreaterThan(0).WithMessage("Please select a program.");

            RuleFor(x => x.DepartmentId)
                .GreaterThan(0).WithMessage("Please select a department.");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Password is required.")
                .MinimumLength(6).WithMessage("Password must be at least 6 characters long.");
        }
    }
}
