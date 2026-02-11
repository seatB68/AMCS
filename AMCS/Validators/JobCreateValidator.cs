using AMCS.Infrastructure.Application.DTOs;
using FluentValidation;

namespace AMCS.Validators;

public sealed class JobCreateValidator : AbstractValidator<JobCreateDto>
{
    public JobCreateValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.Description).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.Budget).GreaterThanOrEqualTo(0);
        RuleFor(x => x.StartDate).NotEmpty();
        RuleFor(x => x.DueDate).GreaterThanOrEqualTo(x => x.StartDate);
    }
}
