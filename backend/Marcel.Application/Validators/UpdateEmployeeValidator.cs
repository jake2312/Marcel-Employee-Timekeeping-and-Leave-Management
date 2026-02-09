using FluentValidation;
using Marcel.Application.DTOs.Employees;
using Marcel.Domain.Constants;

namespace Marcel.Application.Validators;

public class UpdateEmployeeValidator : AbstractValidator<UpdateEmployeeDto>
{
    public UpdateEmployeeValidator()
    {
        RuleFor(x => x.EmployeeCode).NotEmpty().MaximumLength(50);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.DepartmentId).NotEmpty();
        RuleForEach(x => x.Roles)
            .Must(x => RoleConstants.All.Contains(x))
            .WithMessage("Invalid role specified.");
    }
}
