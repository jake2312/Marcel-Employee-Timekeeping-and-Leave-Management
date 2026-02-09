using FluentValidation;
using Marcel.Application.DTOs.Leave;

namespace Marcel.Application.Validators;

public class CreateLeaveRequestValidator : AbstractValidator<CreateLeaveRequestDto>
{
    public CreateLeaveRequestValidator()
    {
        RuleFor(x => x.LeaveTypeId).NotEmpty();
        RuleFor(x => x.DateFrom).LessThanOrEqualTo(x => x.DateTo);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);

        RuleFor(x => x.HalfDayPeriod)
            .NotNull()
            .When(x => x.IsHalfDay)
            .WithMessage("Half-day period is required when filing half-day leave.");

        RuleFor(x => x.DateFrom)
            .Equal(x => x.DateTo)
            .When(x => x.IsHalfDay)
            .WithMessage("Half-day leave can only be filed for a single day.");
    }
}
