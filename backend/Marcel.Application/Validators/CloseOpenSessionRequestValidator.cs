using FluentValidation;
using Marcel.Application.DTOs.Timekeeping;

namespace Marcel.Application.Validators;

public class CloseOpenSessionRequestValidator : AbstractValidator<CloseOpenSessionRequestDto>
{
    public CloseOpenSessionRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Notes).MaximumLength(500);
    }
}
