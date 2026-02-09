using FluentValidation;
using Marcel.Application.DTOs.Employees;

namespace Marcel.Application.Validators;

public class LeaveTypeValidator : AbstractValidator<CreateOrUpdateLeaveTypeDto>
{
    public LeaveTypeValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20);
        RuleFor(x => x.DefaultAllocationDays).GreaterThanOrEqualTo(0);
    }
}
