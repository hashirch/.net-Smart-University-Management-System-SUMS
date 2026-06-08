using FluentValidation;
using SmartAttendance.Core.DTOs;
using SmartAttendance.Core.Entities;

namespace SmartAttendance.Application.Validators
{
    public class ManualAttendanceRequestValidator : AbstractValidator<ManualAttendanceRequest>
    {
        public ManualAttendanceRequestValidator()
        {
            RuleFor(x => x.SessionId)
                .GreaterThan(0).WithMessage("Please select a valid session.");

            RuleFor(x => x.StudentId)
                .GreaterThan(0).WithMessage("Please select a valid student.");

            RuleFor(x => x.Status)
                .NotEmpty().WithMessage("Status is required.")
                .Must(status => status == AttendanceStatuses.Present ||
                                status == AttendanceStatuses.Absent ||
                                status == AttendanceStatuses.Late)
                .WithMessage($"Status must be '{AttendanceStatuses.Present}', '{AttendanceStatuses.Absent}', or '{AttendanceStatuses.Late}'.");
        }
    }
}
