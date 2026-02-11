using AMCS.Infrastructure.Application.DTOs;
using FluentValidation;

namespace AMCS.Validators;

public sealed class JobOfferCreateValidator : AbstractValidator<JobOfferCreateDto>
{
    public JobOfferCreateValidator()
    {
        RuleFor(x => x.ContractorId).NotEmpty();
        RuleFor(x => x.JobId).NotEmpty();
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0);
    }
}
