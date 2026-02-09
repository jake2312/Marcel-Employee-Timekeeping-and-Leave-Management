using FluentValidation;
using Marcel.Application.DTOs.Reports;

namespace Marcel.Application.Validators;

public class AttendanceReportFilterValidator : AbstractValidator<AttendanceReportFilterDto>
{
    public AttendanceReportFilterValidator()
    {
        RuleFor(x => x.From).LessThanOrEqualTo(x => x.To);
        RuleFor(x => x.PageNumber).GreaterThan(0);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 500);
    }
}
