using FluentValidation;
using Marcel.Application.DTOs.Employees;

namespace Marcel.Application.Validators;

public class ShiftValidator : AbstractValidator<CreateOrUpdateShiftDto>
{
    public ShiftValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.RequiredMinutes).GreaterThan(0);
        RuleFor(x => x.GracePeriodMinutes).GreaterThanOrEqualTo(0);
    }
}
