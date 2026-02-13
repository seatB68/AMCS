namespace AMCS.Infrastructure.Messaging;

/// <summary>Command payloads for queue messages. Consumer deserializes these and persists.</summary>
public record JobCreateCommand(
    Guid JobId,
    Guid CustomerId,
    string Description,
    decimal Budget,
    DateTime StartDate,
    DateTime DueDate);

public record JobOfferCreateCommand(
    Guid OfferId,
    Guid JobId,
    Guid ContractorId,
    decimal Price,
    DateTime CreatedAt);

public record JobOfferAcceptCommand(
    Guid JobId,
    Guid OfferId,
    Guid CustomerId,
    Guid ContractorId,
    DateTime AcceptedAt);
