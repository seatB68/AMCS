namespace AMCS.Infrastructure.Application.DTOs;

public record ContractorDto(Guid Id, string Name, decimal Rating);
public record ContractorCreateDto(Guid? Id, string Name, decimal Rating);
