using AMCS.Infrastructure.Application.DTOs;
using FluentValidation;

namespace AMCS.Validators;

public sealed class ContractorCreateValidator : AbstractValidator<ContractorCreateDto>
{
    public ContractorCreateValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(500);
        RuleFor(x => x.Rating).InclusiveBetween(0, 5);
    }
}
