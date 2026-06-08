using FluentValidation;
using SmartAttendance.Core.DTOs;

namespace SmartAttendance.Application.Validators
{
    public class StartSessionRequestValidator : AbstractValidator<StartSessionRequest>
    {
        public StartSessionRequestValidator()
        {
            RuleFor(x => x.CourseId)
                .GreaterThan(0).WithMessage("Please select a valid course.");

            RuleFor(x => x.DurationMinutes)
                .InclusiveBetween(1, 120).WithMessage("Duration must be between 1 and 120 minutes.");
        }
    }
}
