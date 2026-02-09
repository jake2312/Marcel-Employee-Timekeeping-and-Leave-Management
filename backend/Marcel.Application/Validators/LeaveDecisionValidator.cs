using FluentValidation;
using Marcel.Application.DTOs.Leave;

namespace Marcel.Application.Validators;

public class LeaveDecisionValidator : AbstractValidator<LeaveDecisionDto>
{
    public LeaveDecisionValidator()
    {
        RuleFor(x => x.Comments).MaximumLength(500);
    }
}
