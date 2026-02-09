using FluentValidation;
using Marcel.Application.DTOs.Employees;

namespace Marcel.Application.Validators;

public class DepartmentValidator : AbstractValidator<CreateOrUpdateDepartmentDto>
{
    public DepartmentValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20);
    }
}
