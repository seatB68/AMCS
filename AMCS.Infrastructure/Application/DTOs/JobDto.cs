namespace AMCS.Infrastructure.Application.DTOs;

public record JobDto(Guid Id, DateTime StartDate, DateTime DueDate, decimal Budget, string Description, Guid CustomerId, string? CustomerName, Guid? AcceptedOfferId);
public record JobCreateDto(DateTime StartDate, DateTime DueDate, decimal Budget, string Description, Guid CustomerId);
public record JobUpdateDto(DateTime? StartDate, DateTime? DueDate, decimal? Budget, string? Description);
