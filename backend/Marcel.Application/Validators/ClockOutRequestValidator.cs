using FluentValidation;
using Marcel.Application.DTOs.Timekeeping;

namespace Marcel.Application.Validators;

public class ClockOutRequestValidator : AbstractValidator<ClockOutRequestDto>
{
    public ClockOutRequestValidator()
    {
        RuleFor(x => x.Method).NotEmpty().MaximumLength(30);
        RuleFor(x => x.DeviceInfo).MaximumLength(200);
        RuleFor(x => x.Notes).MaximumLength(500);
    }
}
