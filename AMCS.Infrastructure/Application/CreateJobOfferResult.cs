using AMCS.Infrastructure.Application.DTOs;

namespace AMCS.Infrastructure.Application;

/// <summary>Result of job offer creation — either persisted directly or queued.</summary>
public record CreateJobOfferResult(JobOfferDto? Offer, Guid Id, bool IsQueued);
