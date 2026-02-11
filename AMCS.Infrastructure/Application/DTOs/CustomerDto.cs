namespace AMCS.Infrastructure.Application.DTOs;

public record CustomerDto(Guid Id, string FirstName, string LastName);
public record CustomerCreateDto(Guid? Id, string FirstName, string LastName);
