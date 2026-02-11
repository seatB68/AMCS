namespace AMCS.Infrastructure.Application.DTOs;

public record JobOfferDto(Guid Id, decimal Price, Guid JobId, Guid ContractorId, DateTime CreatedAt);
public record JobOfferCreateDto(decimal Price, Guid JobId, Guid ContractorId);
public record JobOfferUpdateDto(decimal Price);
public record AcceptOfferRequest(Guid OfferId, Guid CustomerId);
